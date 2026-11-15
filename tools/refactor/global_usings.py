#!/usr/bin/env python3
# global_usings.py: the "global usings" pass of the refactor (docs/refactor-plan.md, step 3 (a)), as a re-runnable tool.
#
# The rule (from refactor commit 3edb5d5a, kept by the rewrite):
#   1. Every project that has a GlobalUsings.cs gets in it
#        - every module namespace (for WorldServer and Tests: LandmarkEmulator.WorldServer.Game.<Folder> for each folder
#          under LandmarkEmulator.WorldServer/Game whose files declare that namespace), and
#        - every namespace that three or more .cs files of the project import with a plain `using X;`,
#      except the namespaces listed in EXCLUDE below (a namespace whose types would clash if every file saw it).
#   2. A per-file `using X;` whose X is now global (GlobalUsings.cs, the SDK's implicit usings, or a csproj
#      <Using Include="X"/>) is removed. Projects without a GlobalUsings.cs but with implicit usings (LandmarkLocal)
#      only get this step. When a whole run of using lines goes, the blank lines right after it go too, so
#      a file never starts with an empty line (a UTF-8 BOM stays at the very start of the file).
#   3. Never touched: `using static ...;`, `using Alias = ...;` (unless GlobalUsings.cs has the very same alias with
#      the same target), usings inside a namespace block, usings after a preprocessor line (#if ...), and the
#      `using var` / `using (...)` statements in code. Only the using header at the top of a file is read.
#   Files keep their bytes otherwise: BOM, line endings (CRLF / LF, per file) and any non-UTF-8 bytes are preserved.
#   In GlobalUsings.cs new lines are inserted into their group (System, Microsoft, other packages, LandmarkEmulator /
#   LandmarkLocal), each group sorted ordinally, groups separated by one blank line; comments and alias / static
#   globals stay where they are. A GlobalUsings.cs that needs no new namespace is not rewritten at all.
#
# Why a check after --apply is still needed
#   Removing a duplicate of a global using cannot change what the code means. Adding a namespace to GlobalUsings.cs
#   can: a type name may become ambiguous (a build error, e.g. LandmarkEmulator.WebAPI.AccountRules in Tests) or an
#   extension method of the new namespace may win overload resolution (silent). So after --apply: build Release
#   without PDBs (tools/refactor/buildq.sh build) and compare the assemblies with the previous step's: they must be
#   byte-identical, as they were for 3edb5d5a.
#
# How to run (Python 3.8+, standard library only; from anywhere):
#   python tools/refactor/global_usings.py --check              report what would change; exit 1 if anything would
#   python tools/refactor/global_usings.py --check --verbose    ... and list every file and using line
#   python tools/refactor/global_usings.py --apply              make the changes (then build + byte-compare, see above)
#   options: --project <name> (repeatable; default: every project with a GlobalUsings.cs)
#            --repo <dir>     (another checkout / export of the repository; default: the one this script is in)
#
# Exit codes: 0 nothing to do (or --apply done), 1 --check found changes, 2 usage / input error.

import argparse
import os
import re
import sys
import xml.etree.ElementTree as ET
from collections import defaultdict

DEFAULT_REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
SKIP_DIRS = {"bin", "obj", ".git", ".vs"}
GLOBAL_FILE = "GlobalUsings.cs"
THRESHOLD = 3  # a namespace imported by this many files of a project becomes global

# Projects whose GlobalUsings.cs also carries module namespaces: project -> (module root folder, namespace template).
MODULE_ROOTS = {
    "LandmarkEmulator.WorldServer": ("LandmarkEmulator.WorldServer/Game", "LandmarkEmulator.WorldServer.Game.{}"),
    "LandmarkEmulator.Tests": ("LandmarkEmulator.WorldServer/Game", "LandmarkEmulator.WorldServer.Game.{}"),
}

# Namespaces that stay per file even when 3+ files import them (project -> {namespace: reason}).
EXCLUDE = {
    "LandmarkEmulator.Tests": {
        "LandmarkEmulator.WebAPI": "its AccountRules would clash with LandmarkLocal's (3edb5d5a)",
        "Newtonsoft.Json": "its JsonIgnore / JsonSerializer would clash with System.Text.Json's (rewrite step H7b)",
    },
}

# The SDKs' implicit global usings (<ImplicitUsings>enable</ImplicitUsings>), per SDK / UI framework.
IMPLICIT_BASE = ["System", "System.Collections.Generic", "System.IO", "System.Linq", "System.Net.Http",
                 "System.Threading", "System.Threading.Tasks"]
IMPLICIT_WEB = ["System.Net.Http.Json", "Microsoft.AspNetCore.Builder", "Microsoft.AspNetCore.Hosting",
                "Microsoft.AspNetCore.Http", "Microsoft.AspNetCore.Routing", "Microsoft.Extensions.Configuration",
                "Microsoft.Extensions.DependencyInjection", "Microsoft.Extensions.Hosting",
                "Microsoft.Extensions.Logging"]
IMPLICIT_WORKER = ["Microsoft.Extensions.Configuration", "Microsoft.Extensions.DependencyInjection",
                   "Microsoft.Extensions.Hosting", "Microsoft.Extensions.Logging"]
IMPLICIT_WINFORMS = ["System.Drawing", "System.Windows.Forms"]

# `using X;` / `using static X;` / `using A = X;` (optionally `global using ...`), a whole line, nothing after the ';'.
USING_RE = re.compile(r"^\s*(global\s+)?using\s+(static\s+)?(?:([A-Za-z_]\w*)\s*=\s*)?([A-Za-z_][\w.<>,: ]*?)\s*;\s*$")
NAMESPACE_RE = re.compile(r"^\s*namespace\s+([A-Za-z_][\w.]*)")
LINE_RE = re.compile(r"[^\r\n]*(?:\r\n|\n|\r)|[^\r\n]+$")
BOM = "\ufeff"


# ----------------------------------------------------------------------------------------------------------- reading
class Source:
    """One .cs file: its text as lines (each with its own line ending) and whether it starts with a BOM."""

    def __init__(self, path):
        self.path = path
        with open(path, "rb") as f:
            raw = f.read()
        self.bom = raw.startswith(b"\xef\xbb\xbf")
        # surrogateescape: any byte that is not valid UTF-8 survives the round trip unchanged.
        text = raw[3 if self.bom else 0:].decode("utf-8", errors="surrogateescape")
        self.lines = LINE_RE.findall(text)

    def write(self, lines):
        text = "".join(lines)
        data = (b"\xef\xbb\xbf" if self.bom else b"") + text.encode("utf-8", errors="surrogateescape")
        with open(self.path, "wb") as f:
            f.write(data)

    def newline(self):
        """The file's own line ending (the first one found; CRLF when the file has none)."""
        for line in self.lines:
            if line.endswith("\r\n"):
                return "\r\n"
            if line.endswith("\n"):
                return "\n"
            if line.endswith("\r"):
                return "\r"
        return "\r\n"


class Directive:
    def __init__(self, index, is_global, is_static, alias, target):
        self.index = index          # line index in the file
        self.is_global = is_global
        self.is_static = is_static
        self.alias = alias          # None for a plain using
        self.target = target.replace(" ", "")

    @property
    def plain(self):
        return not self.is_static and self.alias is None


def header_directives(src):
    """The using directives of the file's header: everything before the first line that is not blank, a comment,
    `extern alias` or a using directive. A preprocessor line (#if, #region, ...) ends the header as well, so
    conditional usings are never touched."""
    found = []
    in_block_comment = False
    for i, line in enumerate(src.lines):
        s = line.strip()
        if in_block_comment:
            if "*/" in s:
                in_block_comment = False
                if s.split("*/", 1)[1].strip():
                    break
            continue
        if not s or s.startswith("//"):
            continue
        if s.startswith("/*"):
            if "*/" not in s[2:]:
                in_block_comment = True
            elif s.split("*/", 1)[1].strip():
                break
            continue
        if s.startswith("extern alias "):
            continue
        m = USING_RE.match(line.rstrip("\r\n"))
        if not m:
            break
        found.append(Directive(i, bool(m.group(1)), bool(m.group(2)), m.group(3), m.group(4)))
    return found


def declared_namespace(src):
    for line in src.lines:
        m = NAMESPACE_RE.match(line.lstrip(BOM))
        if m:
            return m.group(1)
    return None


# ----------------------------------------------------------------------------------------------------------- projects
def walk_cs(folder):
    """Every .cs file below folder, skipping bin/obj and nested projects (folders with their own .csproj)."""
    for dirpath, dirnames, filenames in os.walk(folder):
        keep = []
        for d in sorted(dirnames):
            if d in SKIP_DIRS:
                continue
            sub = os.path.join(dirpath, d)
            if any(n.endswith(".csproj") for n in os.listdir(sub)):
                continue
            keep.append(d)
        dirnames[:] = keep
        for name in sorted(filenames):
            if name.endswith(".cs"):
                yield os.path.join(dirpath, name)


def csproj_globals(csproj):
    """Namespaces the project file makes global: implicit usings of its SDK plus <Using Include>, minus <Using Remove>."""
    try:
        root = ET.parse(csproj).getroot()
    except ET.ParseError as e:
        raise SystemExit(f"cannot parse {csproj}: {e}")

    def local(tag):
        return tag.rsplit("}", 1)[-1]

    sdk = root.get("Sdk", "") or ""
    props = {}
    includes, removes = [], []
    for el in root.iter():
        tag = local(el.tag)
        if tag == "Import" and el.get("Sdk"):
            sdk = sdk or el.get("Sdk")
        elif tag in ("ImplicitUsings", "UseWindowsForms", "UseWPF"):
            props[tag] = (el.text or "").strip().lower()
        elif tag == "Using":
            if el.get("Alias") or (el.get("Static") or "").lower() == "true":
                continue  # alias / static csproj usings are not plain namespaces
            if el.get("Include"):
                includes.append(el.get("Include").strip())
            if el.get("Remove"):
                removes.append(el.get("Remove").strip())
    result = set(includes)
    if props.get("ImplicitUsings") in ("enable", "true"):
        result.update(IMPLICIT_BASE)
        if sdk.startswith("Microsoft.NET.Sdk.Web"):
            result.update(IMPLICIT_WEB)
        elif sdk.startswith("Microsoft.NET.Sdk.Worker"):
            result.update(IMPLICIT_WORKER)
        if props.get("UseWindowsForms") == "true":
            result.update(IMPLICIT_WINFORMS)
    return result - set(removes)


def module_namespaces(repo, project):
    if project not in MODULE_ROOTS:
        return set()
    folder, template = MODULE_ROOTS[project]
    base = os.path.join(repo, *folder.split("/"))
    found = set()
    if not os.path.isdir(base):
        return found
    for d in sorted(os.listdir(base)):
        sub = os.path.join(base, d)
        if not os.path.isdir(sub) or d in SKIP_DIRS:
            continue
        expected = template.format(d)
        if any(declared_namespace(Source(p)) == expected for p in walk_cs(sub)):
            found.add(expected)
    return found


def group_of(ns):
    """GlobalUsings.cs group order: 0 System, 1 Microsoft, 2 other packages, 3 this repository."""
    first = ns.split(".", 1)[0]
    if first == "System":
        return 0
    if first == "Microsoft":
        return 1
    if first in ("LandmarkEmulator", "LandmarkLocal"):
        return 3
    return 2


def render_globals(gsrc, globals_dirs, new_names):
    """GlobalUsings.cs lines with new_names added to the plain global block. Everything that is not a plain global
    using (comments, aliases, statics) stays where it is; the plain block is rebuilt grouped and sorted."""
    nl = gsrc.newline()
    plain_idx = [d.index for d in globals_dirs if d.plain]
    names = sorted({d.target for d in globals_dirs if d.plain} | set(new_names))
    block = []
    for g in range(4):
        members = sorted((n for n in names if group_of(n) == g), key=lambda s: s.encode())
        if not members:
            continue
        if block:
            block.append(nl)
        block.extend(f"global using {n};{nl}" for n in members)
    lines = list(gsrc.lines)
    if lines and not lines[-1].endswith(("\n", "\r")):
        lines[-1] += nl
    if plain_idx:
        start, end = min(plain_idx), max(plain_idx)
        # The block is rebuilt from start to end, so it may hold only plain globals and blank lines: a comment or an
        # alias between them would be lost. Refuse rather than guess where it belongs.
        plain_set = set(plain_idx)
        for i in range(start, end + 1):
            if i not in plain_set and lines[i].strip():
                raise SystemExit(f"{gsrc.path}: line {i + 1} sits inside the plain global block; "
                                 "move it above or below the block, then re-run")
        return lines[:start] + block + lines[end + 1:]
    # No plain globals yet: the block goes right after the header comment (as 3edb5d5a wrote them).
    return lines + block


# ----------------------------------------------------------------------------------------------------------- the pass
def plan_project(repo, project):
    """What the pass would do for one project: (its GlobalUsings.cs Source or None, {new global: file count},
    {file: (Source, header directives, directives to drop)}, rewritten GlobalUsings.cs lines or None)."""
    pdir = os.path.join(repo, project)
    gpath = os.path.join(pdir, GLOBAL_FILE)
    csprojs = [n for n in os.listdir(pdir) if n.endswith(".csproj")]
    implicit = set()
    for n in csprojs:
        implicit |= csproj_globals(os.path.join(pdir, n))

    # A project without GlobalUsings.cs (e.g. LandmarkLocal) only loses duplicates of its csproj / SDK globals;
    # it never gets a GlobalUsings.cs from this tool.
    gsrc = Source(gpath) if os.path.isfile(gpath) else None
    gdirs = [d for d in header_directives(gsrc) if d.is_global] if gsrc else []
    global_plain = {d.target for d in gdirs if d.plain}
    global_alias = {(d.alias, d.target) for d in gdirs if d.alias is not None and not d.is_static}

    sources = {}
    counts = defaultdict(int)
    for path in walk_cs(pdir):
        if os.path.normcase(path) == os.path.normcase(gpath):
            continue
        src = Source(path)
        dirs = [d for d in header_directives(src) if not d.is_global]
        sources[path] = (src, dirs)
        for target in {d.target for d in dirs if d.plain}:
            counts[target] += 1

    excluded = EXCLUDE.get(project, {})
    wanted = module_namespaces(repo, project) | {ns for ns, c in counts.items() if c >= THRESHOLD}
    if gsrc is None:
        wanted = set()
    new_globals = sorted(ns for ns in wanted - global_plain - implicit if ns not in excluded)
    all_plain = global_plain | implicit | set(new_globals)

    drops = {}
    for path, (src, dirs) in sources.items():
        gone = [d for d in dirs
                if (d.plain and d.target in all_plain)
                or (d.alias is not None and not d.is_static and (d.alias, d.target) in global_alias)]
        if gone:
            drops[path] = (src, dirs, gone)

    new_global_lines = render_globals(gsrc, gdirs, new_globals) if new_globals else None
    return gsrc, {ns: counts.get(ns, 0) for ns in new_globals}, drops, new_global_lines


def remove_lines(src, dirs, gone):
    """The file's lines without the dropped usings. A using run (consecutive using lines) that loses every line may
    also lose the blank lines around it (see below), so no file starts with or gains an empty line."""
    drop = {d.index for d in gone}
    using_idx = {d.index for d in dirs}
    lines = src.lines
    out_drop = set(drop)
    # Find runs of consecutive using lines and check whether each run is fully dropped.
    i = 0
    while i < len(lines):
        if i in using_idx:
            j = i
            while j + 1 < len(lines) and (j + 1) in using_idx:
                j += 1
            if all(k in drop for k in range(i, j + 1)):
                # The run is gone. Its trailing blank lines go too when nothing but blank lines comes before it (the
                # file must not start with an empty line; those leading blanks go as well) or when a blank line
                # already separates it from what comes before; after a comment, one blank line keeps them apart.
                before = [k for k in range(i) if k not in out_drop]
                if all(not lines[k].strip() for k in before) or not lines[before[-1]].strip():
                    if all(not lines[k].strip() for k in before):
                        out_drop.update(before)
                    k = j + 1
                    while k < len(lines) and not lines[k].strip():
                        out_drop.add(k)
                        k += 1
            i = j + 1
        else:
            i += 1
    return [line for n, line in enumerate(lines) if n not in out_drop]


def projects_with_globals(repo):
    """Project folders (directly under the repository root) that have a GlobalUsings.cs, or whose csproj makes
    namespaces global (implicit usings / <Using Include>): the latter only lose duplicate per-file usings."""
    found = []
    for name in sorted(os.listdir(repo)):
        pdir = os.path.join(repo, name)
        if not os.path.isdir(pdir) or name in SKIP_DIRS:
            continue
        csprojs = [n for n in os.listdir(pdir) if n.endswith(".csproj")]
        if not csprojs:
            continue
        if os.path.isfile(os.path.join(pdir, GLOBAL_FILE)) or any(
                csproj_globals(os.path.join(pdir, n)) for n in csprojs):
            found.append(name)
    return found


def main():
    ap = argparse.ArgumentParser(description="Global-usings pass (see the header of this file for the rule).")
    mode = ap.add_mutually_exclusive_group(required=True)
    mode.add_argument("--check", action="store_true", help="report only; exit 1 if anything would change")
    mode.add_argument("--apply", action="store_true", help="rewrite GlobalUsings.cs files and per-file usings")
    ap.add_argument("--project", action="append", help="limit to this project folder (repeatable)")
    ap.add_argument("--repo", default=DEFAULT_REPO, help="repository root (default: this script's repository)")
    ap.add_argument("--verbose", "-v", action="store_true", help="list every file and removed using line")
    args = ap.parse_args()

    repo = os.path.abspath(args.repo)
    all_projects = projects_with_globals(repo)
    projects = args.project or all_projects
    unknown = [p for p in projects if p not in all_projects]
    if unknown:
        print(f"not a project with a {GLOBAL_FILE} or csproj globals: {', '.join(unknown)}", file=sys.stderr)
        return 2

    total_lines = total_files = total_globals = 0
    for project in projects:
        gsrc, new_globals, drops, new_global_lines = plan_project(repo, project)
        n_lines = sum(len(g) for _, _, g in drops.values())
        if not new_globals and not drops:
            if args.verbose:
                print(f"{project}: nothing to do")
            continue
        total_lines += n_lines
        total_files += len(drops)
        total_globals += len(new_globals)
        print(f"{project}: +{len(new_globals)} global(s), -{n_lines} using line(s) in {len(drops)} file(s)")
        for ns, c in new_globals.items():
            print(f"  + global using {ns};  ({c} file(s){', module' if c < THRESHOLD else ''})")
        if args.verbose:
            for path, (_, _, gone) in sorted(drops.items()):
                rel = os.path.relpath(path, repo).replace("\\", "/")
                print(f"  {rel}: " + ", ".join(
                    (f"{d.alias} = " if d.alias else "") + d.target for d in gone))
        if args.apply:
            if new_global_lines is not None and gsrc is not None:
                gsrc.write(new_global_lines)
            for src, dirs, gone in drops.values():
                src.write(remove_lines(src, dirs, gone))

    verb = "changed" if args.apply else "would change"
    print(f"total: {verb} {total_files} file(s): -{total_lines} using line(s), +{total_globals} global(s)")
    if args.apply and (total_lines or total_globals):
        print("next: build Release without PDBs and compare assemblies byte for byte (see this script's header)")
    return 1 if (args.check and (total_lines or total_globals)) else 0


if __name__ == "__main__":
    sys.exit(main())

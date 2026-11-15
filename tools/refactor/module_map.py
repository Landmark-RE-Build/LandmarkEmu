#!/usr/bin/env python3
# module_map.py: writes tools/refactor/module_map.json, the "which module owns this file" map of the world server.
#
# What it does
#   Walks every .cs file under LandmarkEmulator.WorldServer/Game and LandmarkEmulator.WorldServer/Network (bin/ and obj/
#   skipped) and gives each one a module:
#     - Game/<Folder>/...        -> "<Folder>"   (the module folder; sub-folders belong to their module)
#     - Game/<File>.cs           -> "Game"       (the shared helpers at the Game/ root, e.g. Geometry.cs)
#     - Network/...              -> "Network"    (sessions, handlers, message models: one module for now)
#   The rewrite's tools (lane checks, SplitPartial maps, the usings pass report) read this map instead of each guessing
#   ownership from paths again. Module folders are taken from the tree itself, so a new folder (e.g. Game/Content in M1)
#   appears on the next run without editing this script.
#
# Output (UTF-8, LF line endings, sorted, stable across runs so a re-run on an unchanged tree is a no-op diff):
#   {
#     "generator": "tools/refactor/module_map.py",
#     "roots": [...],                              the folders that were walked
#     "modules": { "<Module>": <file count>, ... },
#     "files":   { "<repo-relative path>": "<Module>", ... }
#   }
#
# How to run (from anywhere; paths are taken relative to this script's repository):
#   python tools/refactor/module_map.py            write/refresh tools/refactor/module_map.json
#   python tools/refactor/module_map.py --check    exit 1 (and list the differences) if the committed map is stale
#   python tools/refactor/module_map.py --stdout   print the map instead of writing it
# Needs only the Python 3.8+ standard library.

import argparse
import json
import os
import sys

# Repository root = two levels above this file (tools/refactor/module_map.py).
REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT = os.path.join(REPO, "tools", "refactor", "module_map.json")
PROJECT = "LandmarkEmulator.WorldServer"
ROOTS = ["Game", "Network"]
SKIP_DIRS = {"bin", "obj"}


def module_for(root, rel_parts):
    """Module of one file. rel_parts = path parts below the root folder (the file name is the last part)."""
    if root == "Network":
        return "Network"
    # Game/: a file directly in Game/ is a shared helper of the whole game layer, everything else is its first folder.
    return "Game" if len(rel_parts) == 1 else rel_parts[0]


def build_map():
    files = {}
    for root in ROOTS:
        base = os.path.join(REPO, PROJECT, root)
        for dirpath, dirnames, filenames in os.walk(base):
            dirnames[:] = sorted(d for d in dirnames if d not in SKIP_DIRS)
            for name in filenames:
                if not name.endswith(".cs"):
                    continue
                full = os.path.join(dirpath, name)
                rel_parts = os.path.relpath(full, base).replace("\\", "/").split("/")
                repo_rel = os.path.relpath(full, REPO).replace("\\", "/")
                files[repo_rel] = module_for(root, rel_parts)
    files = dict(sorted(files.items()))
    modules = {}
    for module in files.values():
        modules[module] = modules.get(module, 0) + 1
    return {
        "generator": "tools/refactor/module_map.py",
        "roots": [f"{PROJECT}/{r}" for r in ROOTS],
        "modules": dict(sorted(modules.items())),
        "files": files,
    }


def render(data):
    return json.dumps(data, indent=2, ensure_ascii=False) + "\n"


def main():
    ap = argparse.ArgumentParser(description="Write the WorldServer file -> module map (tools/refactor/module_map.json).")
    mode = ap.add_mutually_exclusive_group()
    mode.add_argument("--check", action="store_true", help="exit 1 if module_map.json is missing or stale")
    mode.add_argument("--stdout", action="store_true", help="print the map instead of writing it")
    args = ap.parse_args()

    data = build_map()
    text = render(data)
    if args.stdout:
        sys.stdout.write(text)
        return 0
    if args.check:
        try:
            with open(OUT, encoding="utf-8") as f:
                old = json.load(f)
        except (OSError, ValueError):
            print("module_map.json missing or unreadable: run python tools/refactor/module_map.py")
            return 1
        old_files, new_files = old.get("files", {}), data["files"]
        diffs = []
        for path in sorted(set(old_files) | set(new_files)):
            if old_files.get(path) != new_files.get(path):
                diffs.append(f"  {path}: {old_files.get(path, '(absent)')} -> {new_files.get(path, '(absent)')}")
        if diffs:
            print(f"module_map.json is stale ({len(diffs)} file(s)):")
            print("\n".join(diffs))
            return 1
        print(f"module_map.json up to date: {len(new_files)} files, {len(data['modules'])} modules.")
        return 0
    # newline="\n": LF on every platform, so Windows and Linux runs write the same bytes.
    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    print(f"wrote tools/refactor/module_map.json: {len(data['files'])} files, {len(data['modules'])} modules.")
    return 0


if __name__ == "__main__":
    sys.exit(main())

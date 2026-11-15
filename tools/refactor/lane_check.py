#!/usr/bin/env python3
"""Checks the lane ownership of the server rework (rewrite step W0.8; docs/refactor-plan.md "The lanes").

Tables (repository-relative paths only; tools/refactor/lane_owners.py wrote the first version):
  tools/refactor/lanes.tsv           every tracked file -> its one lane; folder rows (a trailing /) say where lanes may
                                     add new files
  tools/refactor/packet-owners.tsv   every zone (base, sub, direction) -> its one owner lane
  tools/refactor/packet-owners.d/<lane>.tsv
                                     the rows a lane added itself (same columns): only its own rows, only for a base
                                     where it already owns a row, never a family row (OWNERS_DIR)
  tools/refactor/lane-exceptions.tsv core files and folders one lane may change or add to besides its own (pre-Phase-4
                                     fixups; Track D's and L13's blocks, removed after their merges); reserved for that
                                     lane, refused to all others
  LandmarkEmulator.Tests/Data/server-subs/<lane>.tsv
                                     the real zone subs neither client table names that a lane lists for its new-form
                                     models (base, sub, dir, evidence): only its own file, only bases it owns a row of
                                     (SERVER_SUBS; Phase 4 core step 2)

Modes:
  lane_check.py [--coverage]                    the tables against the working tree: every tracked file has exactly one
                                                row, no row names a missing file, every packet row is unique, every lane
                                                name and path is valid; then the per-lane table (files, lines, families)
  lane_check.py --stats [--markdown]            only the per-lane table (product and test files and lines, packet rows,
                                                raw packet sites, raw entry points, exception rows)
  lane_check.py --lane L5 [--base rewrite] [--head HEAD]
                                                a lane branch: every file it changed since the merge base must be the
                                                lane's (by the tables at the base), every file it added must be in one
                                                of the lane's folders, and in the shared block files only the lane's own
                                                lines may change (see BLOCK_FILES; a LENDS_LANE_FILES lane may also
                                                lower or remove another lane's line), and in another lane's sub-sweep
                                                golden only the cases of the subs the lane owns (SWEEP_GOLDEN), and in
                                                another lane's handler-table slice only the removal of the line of a
                                                model whose file the lane deleted (check_retired_lines); with
                                                --head HEAD, uncommitted
                                                edits to files the lane may not touch are listed as warnings (exit
                                                code unchanged)
  lane_check.py --lane L5 --record [--base rewrite] [--head HEAD] [--write]
                                                the lanes.tsv rows the branch's added / moved / deleted files need, the
                                                files-column paths of packet-owners.tsv / packet-owners.d and the file
                                                rows of lane-exceptions.tsv it deleted (pruned) or moved (renamed) (the
                                                orchestrator runs it after a merge; --write updates the working tree)
  lane_check.py --self-test                     the checks above on a scratch repository

Where a lane may add a file (any of):
  - a folder where it owns a file at the base, or a new folder below one (the nearest existing folder decides);
  - a folder row of lanes.tsv that names the lane or "*";
  - notes/<lane>.md, LandmarkEmulator.Tests/Support/FakeWorld.<lane>.cs, LandmarkEmulator.WorldServer/Game/Content/Defs.<lane>.cs
    (the lane's part of the Defs facade, step S6), data/definitions/pending/<lane>.txt (its new definition kinds until
    Phase 5 regenerates the manifest), or one of the LANE_NAMED paths (its packet-owners.d file, its part of the S0
    table list, its client-table fixture and row-type folders); never another lane's file of these names.
  Never a file of the kinds no lane edits (CORE_PATTERNS), wherever it is. A handler-table or parser golden
  (LandmarkEmulator.Tests/Golden/{Handlers,Parser}/0x<base>-<Family>[-<lane>].txt) only under its own name: the lane in
  the name, or without one the family's lane in packet-owners.tsv (HANDLER_GOLDEN).

Exceptions (lane-exceptions.tsv, read at the merge base like the tables): a file row lets its lane change, move or
delete that core file (or, for a lane that runs alone, LENDS_LANE_FILES, any lane's file); a folder row lets it
add files there. Every other lane is refused those paths, even where lanes.tsv or a folder rule would allow them.

Exit code: 0 = no violation, 1 = violations (listed), 2 = usage or table error.
"""
import argparse
import collections
import os
import re
import shutil
import subprocess
import sys
import tempfile

LANES = ['L1a', 'L1b', 'L2', 'L3', 'L4', 'L5', 'L6', 'L7', 'L8', 'L9', 'L10', 'L11', 'L12', 'L13', 'TrackD', 'core']
WORK_LANES = [l for l in LANES if l != 'core']
LANES_TSV = 'tools/refactor/lanes.tsv'
OWNERS_TSV = 'tools/refactor/packet-owners.tsv'
EXCEPTIONS_TSV = 'tools/refactor/lane-exceptions.tsv'
# The lanes that run alone, so lane-exceptions.tsv may lend them other lanes' files too, not only core files (Phase 4
# core step 3; L13 until Phase 5 core step 4 removed its block). Empty while no such lane runs: the orchestrator adds a
# lane here together with its block in lane-exceptions.tsv and takes both out after the lane merges.
LENDS_LANE_FILES = set()
# The packet-owner rows a lane adds itself (Phase 4 core-unblock): tools/refactor/packet-owners.d/<lane>.tsv, the columns
# of packet-owners.tsv. Read with the main table everywhere it is read (coverage, a lane branch, the tests'
# Architecture/PacketOwners.cs). Rules (check_owner_file): every row's owner is the file's lane; no family row (sub
# "*": the family's lane stays the main table's); the lane already owns a row of the base (main table, or its own file
# at the merge base); one owner per (base, sub, direction) across all the files, and one lane per (base, sub) whatever
# the direction (the handler-table golden slices by (base, sub)).
OWNERS_DIR = 'tools/refactor/packet-owners.d'
OWNER_FILE = OWNERS_DIR + '/%s.tsv'

# Files whose lines belong to lanes: (path, how a changed line names its lane).
#   first  the line's first word is the lane (the ratchet allow-lists, one block per lane)
# (The handler-table golden was one shared block file until the pre-Phase-4 fixups; it is one file per family and lane
# slice now, each with one owner: HANDLER_GOLDEN.)
BLOCK_FILES = {
    'LandmarkEmulator.Tests/Architecture/raw-packet-sites.txt': 'first',
    'LandmarkEmulator.Tests/Architecture/raw-entry-points.txt': 'first',
    'LandmarkEmulator.Tests/Architecture/handler-locations.txt': 'first',
    # The raw-site allow-list (rewrite step W3.6): <lane> <path> <kind> <count> <reason>: <text>, one block per lane.
    'LandmarkEmulator.Tests/Architecture/raw-packet-allowlist.txt': 'first',
    # The game files that may name WorldSession (rewrite step P6): <lane> <path> <count> <reason>, one block per lane.
    'LandmarkEmulator.Tests/Architecture/game-worldsession-allowlist.txt': 'first',
    # The raw-entry allow-list (rewrite step H7b): <lane> <member> <kind> <reason>: <text>, one block per lane.
    'LandmarkEmulator.Tests/Architecture/raw-entry-allowlist.txt': 'first',
    # The client coverage list (rewrite step H7b): <lane> <family> <sub> <reason>: <text>, one block per lane.
    'LandmarkEmulator.Tests/Architecture/client-coverage.txt': 'first',
    # The text the definition files may keep (rewrite step S11): <lane> <path> <key> <count> <reason>: <text>, one block
    # per lane.
    'LandmarkEmulator.Tests/Architecture/definition-text-allowlist.txt': 'first',
}

# The handler-table golden of a family (Tests/Handlers/HandlerTableGoldenTests.cs): 0x<base>-<Family>.txt holds the
# lines of the family's own lane, 0x<base>-<Family>-<lane>.txt those of the subs another lane owns (packet-owners.tsv).
# The parser golden (Tests/Packets/ParserGoldenTests.cs, Phase 4 core step 2) has one file per family named the same
# way under Golden/Parser/. A lane may add such a file only when the name is its own (handler_golden_owner).
HANDLER_GOLDEN = re.compile(r'^LandmarkEmulator\.Tests/Golden/(?:Handlers|Parser)/0x([0-9A-F]{4})-[A-Za-z0-9]+(?:-(%s))?\.txt$'
                            % '|'.join(WORK_LANES))

# The sub-sweep golden of a family (Tests/Handlers/SubSweepGoldenTests.cs, Golden/Sweep/[Admin/]0x<base>-<Family>.txt):
# one file per family, owned by one lane in lanes.tsv, but its cases are per sub. Since Phase 5 core step 4 (wave D) the
# lane that owns a sub in the packet-owner tables may change that sub's cases in another lane's file (a client model of
# its sub moves them: Claims 0x41 L8, 0x43 L6 in L2's file); every other line stays the file owner's (check_sweep).
SWEEP_GOLDEN = re.compile(r'^LandmarkEmulator\.Tests/Golden/Sweep/(?:Admin/)?0x([0-9A-F]{4})-[A-Za-z0-9]+\.txt$')

# A lane's part of the world server's Defs facade (Game/Content/Defs.cs is Track D's; step S6 adds each lane's kinds in
# its own part, pre-Phase-4 fixups).
DEFS_PART = 'LandmarkEmulator.WorldServer/Game/Content/Defs.%s.cs'

# A lane's pending list: the definition kinds it added that data/definitions/manifest.json (core) does not list yet
# (FileDefinitionSource.PendingFolder; Phase 5 regenerates the manifest and deletes the lists).
PENDING_LIST = 'data/definitions/pending/%s.txt'

# Paths named for a lane (%s = the lane): only that lane adds or changes them, whatever folder they are in (even under
# a core pattern such as tools/refactor/); another lane's name is refused even where a folder rule would allow it.
# A lane's allow-list of real zone subs neither of the client's tables names (Tests/Packets/ServerSubs.cs reads it,
# ZoneRegistryTests checks the rows; Phase 4 core step 2): columns base, sub, dir, evidence. A lane lists only bases it
# owns a row of in the packet-owner tables (check_server_subs).
SERVER_SUBS_DIR = 'LandmarkEmulator.Tests/Data/server-subs'
SERVER_SUBS = SERVER_SUBS_DIR + '/%s.tsv'

LANE_NAMED = [
    OWNER_FILE,                                                          # its packet-owner rows
    SERVER_SUBS,                                                         # its allow-list of real subs
    'LandmarkEmulator.Tests/Definitions/StaticTableGoldenTests.%s.cs',   # its part of the S0 table list (steps S0 / S6)
    'LandmarkEmulator.Tests/Packets/ModelRoundTripTests.%s.cs',          # its lenient / need-fields model lists
    'LandmarkEmulator.Tests/Data/ClientTables/%s/',                      # its synthetic client-table fixtures (S10)
    'LandmarkEmulator.Definitions/ClientTables/%s/',                     # its client-table row types (S10)
]


# Golden files named for a lane (Phase 4 core step 2, review of wave B L1): in a golden folder several lanes share, a
# lane's README.<lane>.md and its <lane>-* goldens, and the lanes' parts of the Golden/Packets index
# (Golden/Packets/README.<lane>.md). Only the lane in the name adds or changes them (like LANE_NAMED), coverage checks
# that lanes.tsv gives each to that lane, and owning one does not open the folder to the lane (Lanes.may_add). A
# README.md in a shared golden folder is the core's (shared_golden_folder).
GOLDEN_LANE_FILE = re.compile(r'^LandmarkEmulator\.Tests/Golden/(?:[^/]+/)*(?:README\.(%s)\.md|(%s)-[^/]*)$'
                              % ('|'.join(WORK_LANES), '|'.join(WORK_LANES)))
GOLDEN_LANE_PATTERN = 'LandmarkEmulator.Tests/Golden/**/README.%s.md or %s-* golden'


def golden_lane(path):
    """The lane a golden file is named for (GOLDEN_LANE_FILE), or None."""
    m = GOLDEN_LANE_FILE.match(path)
    return (m.group(1) or m.group(2)) if m else None


def lane_named(path):
    """(lane, pattern) when the path is one of the LANE_NAMED paths of a lane (a folder pattern: anything below it) or
    a golden file named for a lane (GOLDEN_LANE_FILE), else None."""
    named = golden_lane(path)
    if named:
        return named, GOLDEN_LANE_PATTERN
    for pattern in LANE_NAMED:
        rx = '^' + re.escape(pattern).replace('%s', '(%s)' % '|'.join(WORK_LANES))
        rx += '' if pattern.endswith('/') else '$'
        m = re.match(rx, path)
        if m:
            return m.group(1), pattern
    return None

# Files no lane adds or edits wherever they are (the shared protocol tables, the build files, the session, the Player).
CORE_PATTERNS = [
    r'(^|/)GlobalUsings\.cs$', r'\.csproj$', r'\.sln$', r'(^|/)ZoneMessageOpcode\.cs$', r'(^|/)ZoneFamilies\.cs$',
    r'(^|/)ZoneBase\.cs$', r'^LandmarkEmulator\.Protocol/Zone/Subs/', r'^LandmarkEmulator\.WorldServer/Network/WorldSession',
    r'^LandmarkEmulator\.WorldServer/Game/Entities/Player', r'^data/definitions/manifest\.json$', r'^tools/refactor/',
]


class TableError(Exception):
    pass


# ---------------------------------------------------------------------------------------------------------------
def git(repo, *args, check=True):
    r = subprocess.run(['git', '-C', repo] + list(args), capture_output=True)
    if check and r.returncode != 0:
        raise TableError('git %s: %s' % (' '.join(args), r.stderr.decode('utf-8', 'replace').strip()))
    return r.stdout.decode('utf-8', 'replace')


def show(repo, rev, path):
    """A file's text at a revision (None: the working tree), or None when it does not exist there."""
    if rev is None:
        full = os.path.join(repo, path)
        if not os.path.exists(full):
            return None
        with open(full, encoding='utf-8') as f:
            return f.read()
    r = subprocess.run(['git', '-C', repo, 'show', '%s:%s' % (rev, path)], capture_output=True)
    return r.stdout.decode('utf-8', 'replace') if r.returncode == 0 else None


def valid_path(p):
    return (p and not p.startswith('/') and not re.match(r'^[A-Za-z]:', p) and '\\' not in p
            and '..' not in p.split('/') and not p.startswith('./'))


class Lanes:
    """lanes.tsv: file rows and folder rows."""

    def __init__(self, text, name=LANES_TSV):
        self.files = collections.OrderedDict()
        self.folders = []          # (folder with a trailing /, set of lanes or {'*'})
        self.errors = []
        for n, raw in enumerate(text.splitlines(), 1):
            if not raw or raw.startswith('#') or raw == 'path\tlane':
                continue
            parts = raw.split('\t')
            if len(parts) != 2:
                self.errors.append('%s line %d: expected "<path>\\t<lane>", got %r' % (name, n, raw))
                continue
            path, lane = parts
            if not valid_path(path):
                self.errors.append('%s line %d: %r is not a repository-relative path' % (name, n, path))
            if path.endswith('/'):
                lanes = set(lane.split(','))
                bad = [l for l in lanes if l not in WORK_LANES and l != '*']
                if bad:
                    self.errors.append('%s line %d: unknown lane %s' % (name, n, ','.join(bad)))
                self.folders.append((path, lanes))
            else:
                if lane not in LANES:
                    self.errors.append('%s line %d: unknown lane %r' % (name, n, lane))
                if path in self.files:
                    self.errors.append('%s line %d: %s is listed twice' % (name, n, path))
                self.files[path] = lane
        self.by_dir = collections.defaultdict(list)
        for p in self.files:
            self.by_dir[os.path.dirname(p)].append(p)

    def lane_of(self, path):
        """The lane of a file; a file the table does not list gets its folder's lane (the same rule as the tests'
        Architecture/Lanes.cs): its stem's siblings, else the folder's most common lane, else (a folder without listed
        files) the lane of a folder row for exactly that folder naming one lane, else the parent folder's."""
        if path in self.files:
            return self.files[path]
        folder = os.path.dirname(path)
        stem = os.path.basename(path).split('.')[0]
        same = sorted(p for p in self.by_dir.get(folder, []) if os.path.basename(p).split('.')[0] == stem)
        if same:
            return self.files[same[0]]
        rules = {f[:-1]: next(iter(ls)) for f, ls in self.folders if len(ls) == 1 and '*' not in ls}
        d = folder
        while True:
            if d in self.by_dir:
                counts = collections.Counter(self.files[p] for p in self.by_dir[d])
                most = max(counts.values())
                return next(l for l in LANES if counts.get(l) == most)
            # A brand-new folder with a folder row naming one lane: that lane (core step 3; the tests' Lanes.cs too).
            if d in rules:
                return rules[d]
            if d == '':
                return 'core'
            d = os.path.dirname(d)

    def may_add(self, lane, path):
        """Why the lane may add this file (a non-empty reason), or None."""
        named = lane_named(path)
        if named:
            return 'its own %s' % named[1].replace('%s', lane) if named[0] == lane else None
        if any(re.search(p, path) for p in CORE_PATTERNS):
            return None
        if os.path.basename(path) == 'README.md' and self.shared_golden_folder(os.path.dirname(path)):
            return None          # a shared golden folder's README.md is the core's: a lane adds README.<lane>.md
        if path.startswith('notes/'):
            return 'its note file' if path == 'notes/%s.md' % lane else None
        if path == 'LandmarkEmulator.Tests/Support/FakeWorld.%s.cs' % lane:
            return 'its FakeWorld reset file'
        if path == DEFS_PART % lane:
            return 'its part of the Defs facade'
        if path.startswith(PENDING_LIST.rsplit('/', 1)[0] + '/'):
            return 'its pending list of new definition kinds' if path == PENDING_LIST % lane else None
        if re.fullmatch(re.escape(DEFS_PART).replace('%s', r'[^/.]+'), path):
            return None          # another lane's part of the Defs facade (a folder rule must not allow it)
        kind = re.match(r'data/definitions/([^/]+)/', path)
        if kind:
            # A definition kind folder that already holds files belongs to the lanes owning those files: another lane
            # may not add to it (the folder rule below would allow it). A new kind folder stays open to every lane.
            owners = {self.files[p] for p in self.by_dir.get('data/definitions/' + kind.group(1), [])}
            if owners and lane not in owners:
                return None
        for folder, lanes in self.folders:
            if path.startswith(folder) and ('*' in lanes or lane in lanes):
                return 'folder rule ' + folder
        d = os.path.dirname(path)
        while d not in self.by_dir and d:
            d = os.path.dirname(d)
        defs_part = re.compile(re.escape(DEFS_PART).replace('%s', r'[^/.]+'))
        # A lane's Defs part does not give it the rest of Track D's Game/Content/ folder, nor its lane-named goldens the
        # rest of a shared golden folder.
        if d and any(self.files[p] == lane and not defs_part.fullmatch(p) and not golden_lane(p) for p in self.by_dir.get(d, [])):
            return 'a folder it owns files in (%s/)' % d
        return None

    def shared_golden_folder(self, folder):
        """A golden folder several lanes share: under LandmarkEmulator.Tests/Golden/, with a folder rule naming more
        than one lane (or '*'), or holding a file named for a lane (GOLDEN_LANE_FILE)."""
        if not folder.startswith('LandmarkEmulator.Tests/Golden/'):
            return False
        if any(f == folder + '/' and ('*' in ls or len(ls) > 1) for f, ls in self.folders):
            return True
        return any(golden_lane(p) for p in self.by_dir.get(folder, []))


class Exceptions:
    """lane-exceptions.tsv: core files (and folders to add to) that one lane may change besides its own."""

    def __init__(self, text, name=EXCEPTIONS_TSV):
        self.files = collections.OrderedDict()      # path -> (lane, reason)
        self.folders = []                           # (folder with a trailing /, lane, reason)
        self.errors = []
        seen = {}
        for n, raw in enumerate((text or '').splitlines(), 1):
            if not raw or raw.startswith('#') or raw == 'lane\tpath\treason':
                continue
            parts = raw.split('\t')
            if len(parts) != 3 or not parts[2].strip():
                self.errors.append('%s line %d: expected "<lane>\\t<path>\\t<reason>", got %r' % (name, n, raw))
                continue
            lane, path, reason = parts
            if lane not in WORK_LANES:
                self.errors.append('%s line %d: unknown lane %r (a work lane, never core)' % (name, n, lane))
            if not valid_path(path):
                self.errors.append('%s line %d: %r is not a repository-relative path' % (name, n, path))
            if path in seen:
                self.errors.append('%s line %d: %s is listed twice (line %d)' % (name, n, path, seen[path]))
            seen[path] = n
            if path.endswith('/'):
                self.folders.append((path, lane, reason))
            else:
                self.files[path] = (lane, reason)

    def reserved(self, path):
        """(lane, reason, how) of the row that reserves a path: its file row ('file'), else the folder row it is in
        ('folder', the longest), else None."""
        if path in self.files:
            return self.files[path] + ('file',)
        best = None
        for folder, lane, reason in self.folders:
            if path.startswith(folder) and (best is None or len(folder) > len(best[0])):
                best = (folder, lane, reason)
        return (best[1], best[2], 'folder') if best else None


def read_owners(text, name=OWNERS_TSV, need_family=True):
    rows, errors = [], []
    seen = {}
    for n, raw in enumerate(text.splitlines(), 1):
        if not raw or raw.startswith('#') or raw.startswith('base\t'):
            continue
        c = raw.split('\t')
        if len(c) != 8:
            errors.append('%s line %d: expected 8 columns, got %d' % (name, n, len(c)))
            continue
        base, family, sub, sub_name, direction, owner, source, files = c
        if not re.fullmatch(r'0x[0-9A-F]+', base):
            errors.append('%s line %d: base %r' % (name, n, base))
        if not (sub in ('*', '-') or re.fullmatch(r'0x[0-9A-F]+', sub)):
            errors.append('%s line %d: sub %r' % (name, n, sub))
        if direction not in ('C>S', 'S>C', '-', '*') or (sub == '*') != (direction == '*'):
            errors.append('%s line %d: direction %r for sub %r' % (name, n, direction, sub))
        if owner not in LANES:
            errors.append('%s line %d: unknown owner %r' % (name, n, owner))
        key = (base, sub, direction)
        if key in seen:
            errors.append('%s line %d: %s sub %s %s is listed twice (line %d): one owner each' % (name, n, base, sub,
                                                                                                    direction, seen[key]))
        seen[key] = n
        paths = [p for p in files.split(',') if p]
        for p in paths:
            if not valid_path(p):
                errors.append('%s line %d: %r is not a repository-relative path' % (name, n, p))
        rows.append(dict(base=base, family=family, sub=sub, name=sub_name, dir=direction, owner=owner, source=source,
                         files=paths, line=n, table=name))
    if need_family:
        fams = collections.defaultdict(list)
        for r in rows:
            fams[r['base']].append(r)
        for b, rs in fams.items():
            if not any(r['sub'] == '*' for r in rs):
                errors.append('%s: family %s has no family row (sub "*")' % (name, b))
    return rows, errors


def owner_files(repo, rev):
    """{lane: text} of the packet-owners.d files at a revision (None: the working tree). A file whose name is not
    <work lane>.tsv is returned under its file name, so the checks can refuse it."""
    if rev is None:
        folder = os.path.join(repo, OWNERS_DIR)
        names = sorted(os.listdir(folder)) if os.path.isdir(folder) else []
    else:
        out = git(repo, 'ls-tree', '--name-only', rev, OWNERS_DIR + '/', check=False)
        names = sorted(os.path.basename(p) for p in out.splitlines() if p)
    result = collections.OrderedDict()
    for n in names:
        text = show(repo, rev, OWNERS_DIR + '/' + n)
        if text is not None:
            result[n[:-4] if n.endswith('.tsv') and n[:-4] in WORK_LANES else n] = text
    return result


def check_owner_file(lane, text, main_rows, others, own_base_rows=None, tracked_set=None):
    """(errors, rows) of one lane's packet-owners.d file (OWNERS_DIR): its rows against the main table's rows, the
    other lanes' files' rows (others) and, for the base rule, the lane's own file at the merge base (own_base_rows;
    None, as the coverage check reads it: another row of this same file)."""
    if lane not in WORK_LANES:
        return ['%s/%s: not a <work lane>.tsv file' % (OWNERS_DIR, lane)], []
    name = OWNER_FILE % lane
    rows, errors = read_owners(text, name, need_family=False)
    owned_main = {r['base'] for r in main_rows if r['owner'] == lane}
    owned_base = {r['base'] for r in own_base_rows or []}
    keys = {(r['base'], r['sub'], r['dir']): r for r in main_rows + others}
    lanes_of_sub = collections.defaultdict(set)
    for r in main_rows + others:
        lanes_of_sub[(r['base'], r['sub'])].add(r['owner'])
    seen = {}
    for r in rows:
        where = '%s line %d' % (name, r['line'])
        if r['owner'] != lane:
            errors.append('%s: owner %s; a lane adds only its own rows' % (where, r['owner']))
        if r['sub'] == '*':
            errors.append('%s: a family row; family rows stay in %s (the orchestrator\'s)' % (where, OWNERS_TSV))
        if own_base_rows is None:
            owned = r['base'] in owned_main or any(o['base'] == r['base'] and o is not r for o in rows)
        else:
            owned = r['base'] in owned_main or r['base'] in owned_base
        if not owned:
            errors.append('%s: %s has no row owned by %s (a lane adds rows only to a family it already owns a row of)'
                          % (where, r['base'], lane))
        key = (r['base'], r['sub'], r['dir'])
        if key in keys:
            other = keys[key]
            errors.append('%s: %s sub %s %s is already a row of %s (line %d)' % (where, r['base'], r['sub'], r['dir'],
                                                                                other['table'], other['line']))
        if key in seen:
            errors.append('%s: %s sub %s %s is listed twice (line %d)' % (where, r['base'], r['sub'], r['dir'], seen[key]))
        seen[key] = r['line']
        foreign = lanes_of_sub.get((r['base'], r['sub']), set()) - {lane}
        if foreign and r['sub'] != '-':
            errors.append('%s: %s sub %s has a row of %s; one lane per (base, sub) whatever the direction'
                          % (where, r['base'], r['sub'], ','.join(sorted(foreign))))
        if tracked_set is not None:
            for p in r['files']:
                if p not in tracked_set:
                    errors.append('%s: %s is not a tracked file' % (where, p))
    return errors, rows


def check_server_subs(lane, text, owner_rows, name=None):
    """The errors of one lane's server-subs file (SERVER_SUBS): every row is base, sub, dir (C>S or S>C) and evidence,
    and its base has a row owned by the lane in the packet-owner tables (owner_rows: the main table and every lane's
    packet-owners.d file)."""
    name = name or SERVER_SUBS % lane
    if lane not in WORK_LANES:
        return ['%s: not a <work lane>.tsv file' % name]
    owned = {r['base'] for r in owner_rows if r['owner'] == lane}
    errors = []
    for n, raw in enumerate(text.splitlines(), 1):
        if not raw or raw.startswith('#') or raw == 'base\tsub\tdir\tevidence':
            continue
        c = raw.split('\t')
        if (len(c) != 4 or not re.fullmatch(r'0x[0-9A-F]+', c[0]) or not re.fullmatch(r'0x[0-9A-F]+', c[1])
                or c[2] not in ('C>S', 'S>C') or not c[3].strip()):
            errors.append('%s line %d: expected "0x<base>\\t0x<sub>\\tC>S|S>C\\t<evidence>", got %r' % (name, n, raw))
            continue
        if c[0] not in owned:
            errors.append('%s line %d: %s has no row owned by %s (a lane lists subs only of a base it owns a row of)'
                          % (name, n, c[0], lane))
    return errors


def server_subs_files(repo, rev):
    """{file name without .tsv: text} of the server-subs folder at a revision (None: the working tree)."""
    if rev is None:
        folder = os.path.join(repo, SERVER_SUBS_DIR)
        names = sorted(os.listdir(folder)) if os.path.isdir(folder) else []
    else:
        out = git(repo, 'ls-tree', '--name-only', rev, SERVER_SUBS_DIR + '/', check=False)
        names = sorted(os.path.basename(p) for p in out.splitlines() if p)
    result = collections.OrderedDict()
    for n in names:
        if n.endswith('.tsv'):
            text = show(repo, rev, SERVER_SUBS_DIR + '/' + n)
            if text is not None:
                result[n[:-4]] = text
    return result


def all_owner_rows(repo, rev=None):
    """The main table's rows plus every lane's packet-owners.d rows at a revision (None: the working tree)."""
    rows, _ = read_owners(show(repo, rev, OWNERS_TSV) or '')
    for lane, text in owner_files(repo, rev).items():
        rows += read_owners(text, OWNER_FILE % lane, need_family=False)[0]
    return rows


def tracked(repo):
    return sorted(p for p in git(repo, 'ls-files', '-z').split('\0') if p)


def line_count(repo, path):
    try:
        with open(os.path.join(repo, path), 'rb') as f:
            data = f.read()
    except OSError:
        return 0
    if b'\0' in data[:8000]:
        return 0
    return data.count(b'\n') + (1 if data and not data.endswith(b'\n') else 0)


# ---------------------------------------------------------------------------------------------------------------
def coverage(repo, out=print):
    errors = []
    lanes_text, owners_text = show(repo, None, LANES_TSV), show(repo, None, OWNERS_TSV)
    if lanes_text is None or owners_text is None:
        raise TableError('%s or %s is missing' % (LANES_TSV, OWNERS_TSV))
    table = Lanes(lanes_text)
    rows, owner_errors = read_owners(owners_text)
    errors += table.errors + owner_errors
    files = tracked(repo)
    tracked_set = set(files)
    for p in files:
        if p not in table.files:
            errors.append('%s: %s has no owner (add a row, or run --record for the lane that added it)' % (LANES_TSV, p))
    for p in table.files:
        if p not in tracked_set:
            errors.append('%s: %s is not a tracked file (remove the row, or --record the lane that moved it)' % (LANES_TSV, p))
    for r in rows:
        for p in r['files']:
            if p not in tracked_set:
                errors.append('%s line %d: %s is not a tracked file' % (OWNERS_TSV, r['line'], p))
    # The lanes' own packet-owner rows (packet-owners.d): each file against the main table and the other lanes' files.
    files_d = owner_files(repo, None)
    parsed = {l: read_owners(t, OWNER_FILE % l, need_family=False)[0] for l, t in files_d.items() if l in WORK_LANES}
    for lane, text in files_d.items():
        others = [r for l, rs in parsed.items() if l != lane for r in rs]
        errors += check_owner_file(lane, text, rows, others, tracked_set=tracked_set)[0]
    rows = rows + [r for rs in parsed.values() for r in rs]
    # Golden files named for a lane (GOLDEN_LANE_FILE) are that lane's.
    for p in files:
        named = golden_lane(p)
        if named and p in table.files and table.files[p] != named:
            errors.append('%s: %s is named for %s but is %s\'s' % (LANES_TSV, p, named, table.files[p]))
    # The lanes' allow-lists of real subs (SERVER_SUBS): each file a work lane's, each row of a base that lane owns.
    for lane, text in server_subs_files(repo, None).items():
        errors += check_server_subs(lane, text, rows)
    # The exceptions: a file row names a tracked core file (a lane's own file needs none; another lane's file is that
    # lane's alone, except for a lane that runs alone, LENDS_LANE_FILES); a file row inside another lane's folder row
    # would be reserved twice.
    exceptions = Exceptions(show(repo, None, EXCEPTIONS_TSV))
    errors += exceptions.errors
    for p, (lane, _) in exceptions.files.items():
        if p not in tracked_set:
            errors.append('%s: %s is not a tracked file' % (EXCEPTIONS_TSV, p))
        elif table.files.get(p) != 'core' and lane not in LENDS_LANE_FILES:
            errors.append('%s: %s is %s\'s in %s; an exception only lends a core file' % (EXCEPTIONS_TSV, p, table.files.get(p),
                                                                                       LANES_TSV))
        folder = next((f for f, l, _ in exceptions.folders if p.startswith(f) and l != lane), None)
        if folder:
            errors.append('%s: %s is in %s, reserved for another lane' % (EXCEPTIONS_TSV, p, folder))
    # The ratchet allow-lists name each line's lane; it must be the file's lane where the line names a file.
    hl = show(repo, None, 'LandmarkEmulator.Tests/Architecture/handler-locations.txt') or ''
    for n, raw in enumerate(hl.splitlines(), 1):
        parts = raw.split()
        if len(parts) == 2 and not raw.startswith('#') and table.lane_of(parts[1]) != parts[0]:
            errors.append('handler-locations.txt line %d: %s is lane %s in %s' % (n, parts[1], table.lane_of(parts[1]),
                                                                                  LANES_TSV))
    al = show(repo, None, 'LandmarkEmulator.Tests/Architecture/raw-packet-allowlist.txt') or ''
    for n, raw in enumerate(al.splitlines(), 1):
        parts = raw.split()
        if len(parts) >= 5 and not raw.startswith('#') and table.lane_of(parts[1]) != parts[0]:
            errors.append('raw-packet-allowlist.txt line %d: %s is lane %s in %s' % (n, parts[1], table.lane_of(parts[1]),
                                                                                    LANES_TSV))
    dt = show(repo, None, 'LandmarkEmulator.Tests/Architecture/definition-text-allowlist.txt') or ''
    for n, raw in enumerate(dt.splitlines(), 1):
        parts = raw.split()
        if len(parts) >= 6 and not raw.startswith('#') and table.lane_of(parts[1]) != parts[0]:
            errors.append('definition-text-allowlist.txt line %d: %s is lane %s in %s' % (n, parts[1], table.lane_of(parts[1]),
                                                                                         LANES_TSV))
    for e in errors:
        out('ERROR ' + e)
    stats(repo, table, rows, out)
    out('%d files, %d packet rows: %s' % (len(files), len(rows), 'OK' if not errors else '%d errors' % len(errors)))
    return 1 if errors else 0


TEST_ROOT = 'LandmarkEmulator.Tests/'
RAW_SITES = 'LandmarkEmulator.Tests/Architecture/raw-packet-sites.txt'
RAW_ENTRIES = 'LandmarkEmulator.Tests/Architecture/raw-entry-points.txt'
# Since rewrite step H7b every raw site left is on the allow-list (<lane> <path> <kind> <count> <reason>: <text>), and
# raw-packet-sites.txt has no count line.
RAW_SITES_ALLOWED = 'LandmarkEmulator.Tests/Architecture/raw-packet-allowlist.txt'
# ... and every raw entry point left on its allow-list (<lane> <member> <kind> <reason>: <text>, one method a line).
RAW_ENTRIES_ALLOWED = 'LandmarkEmulator.Tests/Architecture/raw-entry-allowlist.txt'


def ratchet_counts(repo, path):
    """The counts of a ratchet allow-list (<lane> <kind> <count> lines) summed per lane."""
    counts = collections.Counter()
    for line in (show(repo, None, path) or '').splitlines():
        parts = line.split()
        if len(parts) == 3 and not line.startswith('#') and parts[2].isdigit():
            counts[parts[0]] += int(parts[2])
    return counts


def allowlist_counts(repo, path, column):
    """The sites of a ratchet allow-list summed per lane: the count in the given column of each line (its lane first),
    or 1 a line when column is None (a list of one member per line)."""
    counts = collections.Counter()
    for line in (show(repo, None, path) or '').splitlines():
        parts = line.split()
        if not parts or line.startswith('#'):
            continue
        if column is None:
            counts[parts[0]] += 1
        elif len(parts) > column and parts[column].isdigit():
            counts[parts[0]] += int(parts[column])
    return counts


def stats(repo, table, rows, out=print, markdown=False):
    """Per lane, for scheduling the Phase 4 lanes: its files outside LandmarkEmulator.Tests/ (product: code, data, docs)
    and inside it (tests: code, goldens, test data), with their C# share and their lines (text files; a binary file
    counts 0), its packet-owners.tsv rows (family rows; families it owns a row of; sub rows), the raw packet sites and
    raw game entry points of its block in the two ratchet allow-lists, and its lane-exceptions.tsv rows."""
    c = collections.defaultdict(collections.Counter)
    for p, lane in table.files.items():
        n = line_count(repo, p)
        side = 'test' if p.startswith(TEST_ROOT) else 'prod'
        c[lane][side + ' files'] += 1
        c[lane][side + ' lines'] += n
        if p.endswith('.cs'):
            c[lane][side + ' cs'] += 1
            c[lane][side + ' cs lines'] += n
    fam_any = collections.defaultdict(set)
    for r in rows:
        c[r['owner']]['families' if r['sub'] == '*' else 'sub rows'] += 1
        fam_any[r['owner']].add(r['base'])
    for lane, bases in fam_any.items():
        c[lane]['with a sub'] = len(bases)
    for lane, n in (ratchet_counts(repo, RAW_SITES) + allowlist_counts(repo, RAW_SITES_ALLOWED, 3)).items():
        c[lane]['raw sites'] = n
    for lane, n in (ratchet_counts(repo, RAW_ENTRIES) + allowlist_counts(repo, RAW_ENTRIES_ALLOWED, None)).items():
        c[lane]['raw entries'] = n
    exceptions = Exceptions(show(repo, None, EXCEPTIONS_TSV))
    for lane, _ in exceptions.files.values():
        c[lane]['exceptions'] += 1
    for _, lane, _ in exceptions.folders:
        c[lane]['exceptions'] += 1
    columns = ['prod files', 'prod cs', 'prod lines', 'prod cs lines', 'test files', 'test cs', 'test lines', 'families',
               'with a sub', 'sub rows', 'raw sites', 'raw entries', 'exceptions']
    total = collections.Counter()
    for lane in LANES:
        for k in columns:
            total[k] += c[lane][k]
    total['with a sub'] = len({r['base'] for r in rows})
    if markdown:
        out('| lane | ' + ' | '.join(columns) + ' |')
        out('|---|' + '---:|' * len(columns))
        for lane in LANES + ['total']:
            v = total if lane == 'total' else c[lane]
            out('| %s | ' % lane + ' | '.join(str(v[k]) for k in columns) + ' |')
    else:
        widths = [max(len(k), 6) for k in columns]
        out('%-7s ' % 'lane' + ' '.join(k.rjust(w) for k, w in zip(columns, widths)))
        for lane in LANES + ['total']:
            v = total if lane == 'total' else c[lane]
            out('%-7s ' % lane + ' '.join(str(v[k]).rjust(w) for k, w in zip(columns, widths)))
    out('(prod: tracked files outside %s, test: inside it; lines: text lines; families: the family rows (sub "*") a lane '
        'owns in %s; with a sub: the families it owns at least one row of; sub rows: its (base, sub, direction) rows; raw '
        'sites / raw entries: the sum of its block in %s and %s / %s and %s; exceptions: its rows in %s)'
        % (TEST_ROOT, OWNERS_TSV, RAW_SITES.rsplit('/', 1)[1], RAW_SITES_ALLOWED.rsplit('/', 1)[1],
           RAW_ENTRIES.rsplit('/', 1)[1], RAW_ENTRIES_ALLOWED.rsplit('/', 1)[1], EXCEPTIONS_TSV))


# ---------------------------------------------------------------------------------------------------------------
def changes(repo, base, head):
    """(status, old path, new path) of every file the branch changed since its merge base with base."""
    mb = git(repo, 'merge-base', base, head).strip()
    out = git(repo, 'diff', '--name-status', '-z', '-M', mb, head)
    parts = [p for p in out.split('\0')]
    result = []
    i = 0
    while i < len(parts) and parts[i]:
        status = parts[i]
        if status[0] in 'RC':
            result.append((status[0], parts[i + 1], parts[i + 2]))
            i += 3
        else:
            result.append((status[0], parts[i + 1], parts[i + 1]))
            i += 2
    return mb, result


def changed_lines(repo, base, head, path):
    """(removed, added) lines of a file between two revisions."""
    out = git(repo, 'diff', '-U0', '--no-color', base, head, '--', path)
    removed, added = [], []
    for line in out.splitlines():
        if line.startswith(('---', '+++')):
            continue
        if line.startswith('-'):
            removed.append(line[1:])
        elif line.startswith('+'):
            added.append(line[1:])
    return removed, added


def handler_golden_owner(path, owner_rows):
    """The lane a handler-table or parser golden belongs to by its name (HANDLER_GOLDEN): the lane in the name, else
    the family row's owner of its base in packet-owners.tsv (core when the base has none); None for any other path."""
    m = HANDLER_GOLDEN.match(path)
    if not m:
        return None
    if m.group(2):
        return m.group(2)
    base = int(m.group(1), 16)
    return next((r['owner'] for r in owner_rows if r['sub'] == '*' and int(r['base'], 16) == base), 'core')


def check_lane(repo, lane, base, head, out=print):
    if lane not in WORK_LANES:
        raise TableError('unknown lane %r (lanes: %s)' % (lane, ', '.join(WORK_LANES)))
    mb, changed = changes(repo, base, head)
    lanes_text, owners_text = show(repo, mb, LANES_TSV), show(repo, mb, OWNERS_TSV)
    if lanes_text is None or owners_text is None:
        raise TableError('%s or %s is missing at the merge base %s' % (LANES_TSV, OWNERS_TSV, mb[:10]))
    table = Lanes(lanes_text)
    if table.errors:
        raise TableError('; '.join(table.errors[:5]))
    owner_rows, owner_errors = read_owners(owners_text)
    if owner_errors:
        raise TableError('; '.join(owner_errors[:5]))
    exceptions = Exceptions(show(repo, mb, EXCEPTIONS_TSV))
    if exceptions.errors:
        raise TableError('; '.join(exceptions.errors[:5]))
    violations = []

    def own(path, what):
        owner = table.files.get(path)
        if path in exceptions.files:
            holder, reason = exceptions.files[path]
            if holder != lane:
                violations.append('%s %s: reserved for %s (%s: %s)' % (what, path, holder, EXCEPTIONS_TSV, reason))
        elif path in BLOCK_FILES:
            violations.extend(check_block(repo, lane, mb, head, path))
        elif what == 'changed' and owner not in (None, lane) and SWEEP_GOLDEN.match(path):
            violations.extend(check_sweep(repo, lane, mb, head, path, owner, all_owner_rows(repo, mb)))
        elif what == 'changed' and owner not in (None, lane) and HANDLER_GOLDEN.match(path) and deleted_models:
            violations.extend(check_retired_lines(repo, lane, mb, head, path, owner, deleted_models))
        elif owner is None:
            violations.append('%s %s: no row in %s at the base (the orchestrator assigns it first)' % (what, path, LANES_TSV))
        elif owner != lane:
            violations.append('%s %s: owned by %s' % (what, path, owner))

    def add(path, what):
        named = handler_golden_owner(path, owner_rows)
        reserved = exceptions.reserved(path)
        if reserved and reserved[0] != lane:
            violations.append('%s %s: reserved for %s (%s: %s)' % (what, path, reserved[0], EXCEPTIONS_TSV, reserved[1]))
        elif reserved and (reserved[2] == 'file' or not any(re.search(p, path) for p in CORE_PATTERNS)):
            pass                     # the lane's exception: a file it may change, or a folder it may add to
        elif path in table.files and table.files[path] != lane:
            violations.append('%s %s: owned by %s' % (what, path, table.files[path]))
        elif path not in table.files and named is not None and named != lane:
            violations.append('%s %s: the handler table of %s (its name says whose lines it holds)' % (what, path, named))
        elif path not in table.files and not table.may_add(lane, path):
            violations.append('%s %s: not in a folder of %s (the orchestrator assigns new folders)' % (what, path, lane))

    # The classes declared in the files the lane deleted (its own at the base): a retired model's handler-table line may
    # leave another lane's slice with it (check_retired_lines).
    deleted_models = set()
    for status, old, new in changed:
        if status == 'D' and table.files.get(old) == lane and old.endswith('.cs'):
            deleted_models.update(re.findall(r'\bclass\s+([A-Za-z_]\w*)', show(repo, mb, old) or ''))

    for status, old, new in changed:
        if status == 'A':
            add(new, 'added')
        elif status in 'MT':
            own(new, 'changed')
        elif status == 'D':
            own(old, 'deleted')
        elif status == 'R':
            own(old, 'moved away')
            add(new, 'moved to')
        elif status == 'C':
            add(new, 'copied to')
        else:
            violations.append('%s %s: unexpected change %s' % ('?', new, status))
    # The lane's own packet-owner rows (OWNERS_DIR), whenever it has the file: the rules against the tables at the merge
    # base (the main table, the other lanes' files, its own file there) and the files tracked at the head (so a commit
    # that deletes a file its rows name is told to take the name out of the files column).
    own_file = OWNER_FILE % lane
    text = show(repo, head, own_file)
    if text is not None:
        base_files = owner_files(repo, mb)
        others = [r for l, t in base_files.items() if l != lane and l in WORK_LANES
                  for r in read_owners(t, OWNER_FILE % l, need_family=False)[0]]
        own_base = read_owners(base_files.get(lane, ''), own_file, need_family=False)[0]
        head_tracked = set(p for p in git(repo, 'ls-tree', '-r', '--name-only', '-z', head).split('\0') if p)
        violations.extend(check_owner_file(lane, text, owner_rows, others, own_base_rows=own_base,
                                           tracked_set=head_tracked)[0])
    # The lane's allow-list of real subs (SERVER_SUBS), whenever it has the file: every row of a base the lane owns a
    # row of, in the packet-owner tables at the merge base plus its own packet-owners.d file at the head (a lane may add
    # the owner row in the same commit).
    subs_text = show(repo, head, SERVER_SUBS % lane)
    if subs_text is not None:
        head_own = read_owners(show(repo, head, own_file) or '', own_file, need_family=False)[0]
        base_rows = all_owner_rows(repo, mb)
        violations.extend(check_server_subs(lane, subs_text, base_rows + head_own))
    for v in violations:
        out('VIOLATION ' + v)
    # Uncommitted edits (only when the head is the working tree's): the same rules, as warnings, so a lane sees a stray
    # edit before it commits it; the exit code does not change.
    if head == 'HEAD':
        for w in uncommitted_warnings(repo, lane, table, exceptions, owner_rows):
            out('WARNING ' + w)
    out('%s: %d files changed since %s, %s' % (lane, len(changed), mb[:10],
                                                'OK' if not violations else '%d violations' % len(violations)))
    return 1 if violations else 0


def uncommitted_warnings(repo, lane, table, exceptions, owner_rows):
    """The working tree's uncommitted changes (staged, unstaged, untracked) to paths the lane may not touch, by the
    tables at the merge base (table, exceptions, owner_rows): a changed or deleted file that is not the lane's, an
    untracked file it may not add."""
    out = git(repo, 'status', '--porcelain', '-z', '--untracked-files=all')
    parts = [p for p in out.split('\0')]
    warnings = []
    i = 0
    while i < len(parts) and parts[i]:
        entry = parts[i]
        code, path = entry[:2], entry[3:]
        i += 1
        if code[0] in 'RC':
            i += 1           # the old path follows a rename / copy
        if path in BLOCK_FILES or SWEEP_GOLDEN.match(path):
            continue         # the ratchet lists and the sweep goldens: their lines are checked once committed
        reserved = exceptions.reserved(path)
        if reserved and reserved[0] != lane:
            warnings.append('uncommitted %s: reserved for %s (%s)' % (path, reserved[0], EXCEPTIONS_TSV))
        elif reserved:
            continue
        elif path in table.files:
            if table.files[path] != lane:
                warnings.append('uncommitted %s: owned by %s' % (path, table.files[path]))
        else:
            named = handler_golden_owner(path, owner_rows)
            if named is not None and named != lane:
                warnings.append('uncommitted %s: the golden of %s' % (path, named))
            elif not table.may_add(lane, path):
                warnings.append('uncommitted %s: not in a folder of %s' % (path, lane))
    return warnings


def sweep_cases(text):
    """(header lines, [(case key, block text)]) of a sub-sweep golden: the '#' lines, then one block per case line
    ('0x43 empty: ...') with the packet lines under it."""
    header, cases = [], []
    for line in (text or '').split('\n'):
        if line.startswith('#') and not cases:
            header.append(line)
        elif re.match(r'^0x[0-9A-F]+ ', line):
            cases.append([line.split(':', 1)[0], line])
        elif cases:
            cases[-1][1] += '\n' + line
        elif line.strip():
            header.append(line)
    return header, [tuple(c) for c in cases]


def check_sweep(repo, lane, base, head, path, owner, owner_rows):
    """The violations of a lane's change to another lane's sub-sweep golden (SWEEP_GOLDEN): only the cases of the subs
    the lane owns a row of (any direction) in the packet-owner tables at the base may change, appear or go; the header
    and every other case stay as they are, in the same order."""
    m = SWEEP_GOLDEN.match(path)
    family = int(m.group(1), 16)
    mine = {int(r['sub'], 16) for r in owner_rows if r['owner'] == lane and int(r['base'], 16) == family
            and re.fullmatch(r'0x[0-9A-F]+', r['sub'])}

    def sub_of(key):
        return int(key.split()[0], 16)

    old_header, old_cases = sweep_cases(show(repo, base, path))
    new_header, new_cases = sweep_cases(show(repo, head, path))
    bad = []
    if old_header != new_header:
        bad.append('%s: the header changed: only %s (the file\'s owner) edits it' % (path, owner))
    others_old = [c for c in old_cases if sub_of(c[0]) not in mine]
    others_new = [c for c in new_cases if sub_of(c[0]) not in mine]
    if others_old != others_new:
        changed = sorted({k for k, _ in set(others_old) ^ set(others_new)}) or ['(their order)']
        bad.append('%s: cases of subs %s does not own changed (%s): only the cases of its own subs (%s) may change; the '
                   'rest are %s\'s' % (path, lane, ', '.join(changed[:5]),
                                         ', '.join('0x%X' % s for s in sorted(mine)) or 'none', owner))
    return bad


def ratchet_key(line):
    """(the fields before the count, the count) of a block-file line. The count is the third or fourth field when that
    is a number, with any reason after it left out of the key, so a lent lane may lower a count and reword its reason
    (<lane> <kind> <count>; game-worldsession-allowlist.txt <lane> <path> <count> <reason>; raw-packet-allowlist.txt
    and definition-text-allowlist.txt <lane> <path> <kind> <count> <reason>: <text>); else a line ending in a number
    has it as the count; a line without one (handler-locations.txt <lane> <path>, raw-entry-allowlist.txt and
    client-coverage.txt <lane> <name> <kind> <reason>: <text>) is its own key with the count None."""
    parts = line.split()
    for i in (2, 3):
        if len(parts) > i and parts[i].isdigit():
            return tuple(parts[:i]), int(parts[i])
    if len(parts) >= 3 and parts[-1].isdigit():
        return tuple(parts[:-1]), int(parts[-1])
    return tuple(parts), None


def check_retired_lines(repo, lane, base, head, path, owner, deleted_models):
    """The violations of a lane's change to another lane's handler-table slice (HANDLER_GOLDEN) when the lane retired a
    model (Phase 5 core step 5; docs/packets/recipe.md "Retire"): the slice may only lose the "message" lines of the
    models whose file the lane deleted in the same range (deleted_models, the classes those files declared); no line may
    be added and no other line may change or go."""
    removed, added = changed_lines(repo, base, head, path)
    bad = []
    if added:
        bad.append('%s: lines added to the handler table of %s: a retiring lane only removes the lines of its own deleted '
                   'models' % (path, owner))
    for line in removed:
        parts = [p.strip() for p in line.split(' | ')]
        model = parts[-1].split(':')[0].strip() if len(parts) >= 4 and parts[2].startswith('message ') else None
        if model not in deleted_models:
            bad.append('%s: line "%s" removed from the handler table of %s: only the line of a model whose file %s '
                       'deleted may go' % (path, line[:80], owner, lane))
    return bad


def check_block(repo, lane, base, head, path):
    """The violations of one block file (BLOCK_FILES): only the lane's own lines may change, the header lines are the
    orchestrator's. A lane that runs alone (LENDS_LANE_FILES) converts other lanes' sites, so on its branch another
    lane's line may also fall (the same line with a lower count) or go away (Phase 5 core step 4; the L13 merge accepted
    41 such lines by hand); it may never rise, keep its count, be respelled or be added."""
    removed, added = changed_lines(repo, base, head, path)
    bad = []
    lent = lane in LENDS_LANE_FILES
    others_added = collections.defaultdict(list)   # a lent lane: another lane's added lines by their key
    for sign, lines in (('-', removed), ('+', added)):
        for line in lines:
            if not line.strip():
                continue
            if line.startswith('#'):
                bad.append('%s: header line %s%r: only the orchestrator edits it' % (path, sign, line))
                continue
            owner = line.split()[0]
            if owner == lane:
                continue
            if not lent:
                bad.append('%s: line %s%r belongs to %s' % (path, sign, line.strip(), owner))
            elif sign == '+':
                others_added[ratchet_key(line)[0]].append(line)
    if lent:
        for line in removed:
            if not line.strip() or line.startswith('#') or line.split()[0] == lane:
                continue
            key, count = ratchet_key(line)
            if not others_added.get(key):
                continue                             # the line went away: allowed
            new = others_added[key].pop(0)
            new_count = ratchet_key(new)[1]
            if count is None or new_count is None or new_count >= count:
                bad.append('%s: line %r of %s became %r: a lent lane only lowers or removes another lane\'s line'
                           % (path, line.strip(), line.split()[0], new.strip()))
        for lines in others_added.values():
            for line in lines:
                bad.append('%s: line +%r belongs to %s: a lent lane only lowers or removes another lane\'s line'
                           % (path, line.strip(), line.split()[0]))
    return bad


def pair_moves(changed, head_names=None):
    """A delete and an add of the same file name (git saw no rename: the content changed too much, e.g. a namespace
    line and a header on a short file) taken as one move (Phase 4 core step 3: the ChatHandler.cs and two L12 model
    moves lost their rows before). A pair needs the name to be deleted once and added once in the range and (Phase 5
    core step 4) either the same parent folder name on both sides (a folder moved or renamed above it) or a name that
    only the added file has at the head (head_names: the file-name counts of the head's tracked files; None: the range
    alone decides), so one deleted README.md and an unrelated new README.md in another folder stay a delete and an
    add. Other entries unchanged."""
    names = collections.Counter()
    for status, old, new in changed:
        if status == 'D':
            names[('D', os.path.basename(old))] += 1
        elif status == 'A':
            names[('A', os.path.basename(new))] += 1
    adds = {os.path.basename(new): new for status, old, new in changed if status == 'A'}
    pairs = {}
    for status, old, new in changed:
        name = os.path.basename(old)
        if status != 'D' or names[('D', name)] != 1 or names[('A', name)] != 1:
            continue
        added = adds[name]
        same_parent = os.path.basename(os.path.dirname(old)) == os.path.basename(os.path.dirname(added))
        unique = head_names is None or head_names.get(name, 0) <= 1
        if same_parent or unique:
            pairs[name] = old
    result = []
    for status, old, new in changed:
        name = os.path.basename(new if status == 'A' else old)
        if status == 'D' and name in pairs:
            continue
        if status == 'A' and name in pairs:
            result.append(('R', pairs[name], new))
            continue
        result.append((status, old, new))
    return result


def record(repo, lane, base, head, write, out=print):
    mb, changed = changes(repo, base, head)
    head_names = collections.Counter(os.path.basename(p)
                                     for p in git(repo, 'ls-tree', '-r', '--name-only', '-z', head).split('\0') if p)
    changed = pair_moves(changed, head_names)
    table = Lanes(show(repo, None, LANES_TSV) or '')
    rows = collections.OrderedDict(table.files)
    notes = []
    for status, old, new in changed:
        if status == 'D' and old in rows:
            del rows[old]
            notes.append('- %s' % old)
        elif status == 'R':
            if new in rows:
                # The branch moved the row itself (the W3-8 merge: its L12 row became the --lane value): keep its lane,
                # and only drop a row the old path still has.
                if rows.pop(old, None) is not None:
                    notes.append('- %s' % old)
                continue
            owner = rows.pop(old, lane)
            rows[new] = owner
            notes.append('~ %s -> %s\t%s' % (old, new, owner))
        elif status in 'AC' and new not in rows:
            rows[new] = lane
            notes.append('+ %s\t%s' % (new, lane))
    for n in notes:
        out(n)
    if write and notes:
        text = show(repo, None, LANES_TSV)
        head_lines = [l for l in text.splitlines() if l.startswith('#') or l == 'path\tlane']
        folder_lines = ['%s\t%s' % (f, ','.join(sorted(ls, key=lambda x: LANES.index(x) if x in LANES else -1)))
                        for f, ls in table.folders]
        file_lines = ['%s\t%s' % (p, rows[p]) for p in sorted(rows)]
        with open(os.path.join(repo, LANES_TSV), 'w', encoding='utf-8', newline='\n') as f:
            f.write('\n'.join(head_lines + folder_lines + file_lines) + '\n')
        out('%s updated (%d rows changed)' % (LANES_TSV, len(notes)))
    # The files column of the packet-owner tables (Phase 4 core step 2; the orchestrator pruned it by hand before): a
    # file the range deleted leaves the column, a moved one is renamed there.
    deleted = {old for status, old, _ in changed if status == 'D'}
    moved = {old: new for status, old, new in changed if status == 'R'}
    for table_path in [OWNERS_TSV] + [OWNERS_DIR + '/' + n for n in sorted(os.listdir(os.path.join(repo, OWNERS_DIR)))
                                      if n.endswith('.tsv')] if os.path.isdir(os.path.join(repo, OWNERS_DIR)) else [OWNERS_TSV]:
        text = show(repo, None, table_path)
        if text is None:
            continue
        lines, edits = [], 0
        for raw in text.split('\n'):
            c = raw.split('\t')
            if len(c) == 8 and not raw.startswith('#') and not raw.startswith('base\t') and c[7]:
                paths = [p for p in c[7].split(',') if p]
                kept = [moved.get(p, p) for p in paths if p not in deleted]
                if kept != paths:
                    for p in paths:
                        if p in deleted:
                            out('- %s: %s %s sub %s %s: %s' % (table_path, c[0], c[1], c[2], c[4], p))
                        elif p in moved:
                            out('~ %s: %s %s sub %s %s: %s -> %s' % (table_path, c[0], c[1], c[2], c[4], p, moved[p]))
                    c[7] = ','.join(kept)
                    raw = '\t'.join(c)
                    edits += 1
            lines.append(raw)
        if write and edits:
            with open(os.path.join(repo, table_path), 'w', encoding='utf-8', newline='\n') as f:
                f.write('\n'.join(lines))
            out('%s updated (%d rows changed)' % (table_path, edits))
    # The file rows of lane-exceptions.tsv (Phase 5 core step 4; the Track D merge fixed three by hand): a lent file the
    # range deleted loses its row, a moved one is renamed. Folder rows stay (they lend a place, not a file).
    text = show(repo, None, EXCEPTIONS_TSV)
    if text is not None:
        lines, edits = [], 0
        for raw in text.split('\n'):
            c = raw.split('\t')
            if len(c) == 3 and not raw.startswith('#') and raw != 'lane\tpath\treason' and not c[1].endswith('/'):
                if c[1] in deleted:
                    out('- %s: %s %s' % (EXCEPTIONS_TSV, c[0], c[1]))
                    edits += 1
                    continue
                if c[1] in moved:
                    out('~ %s: %s %s -> %s' % (EXCEPTIONS_TSV, c[0], c[1], moved[c[1]]))
                    c[1] = moved[c[1]]
                    raw = '\t'.join(c)
                    edits += 1
            lines.append(raw)
        if write and edits:
            with open(os.path.join(repo, EXCEPTIONS_TSV), 'w', encoding='utf-8', newline='\n') as f:
                f.write('\n'.join(lines))
            out('%s updated (%d rows changed)' % (EXCEPTIONS_TSV, edits))
    return 0


# ---------------------------------------------------------------------------------------------------------------
def self_test():
    root = tempfile.mkdtemp(prefix='lane_check_', dir=os.environ.get('LMEMU_TMP') or None)
    passed, failed = [], []

    def expect(name, code, want):
        (passed if code == want else failed).append(name)
        if code != want:
            print('FAIL %s: exit %d, expected %d' % (name, code, want))

    def run(*args):
        r = subprocess.run(['git', '-C', root] + list(args), capture_output=True)
        if r.returncode:
            raise RuntimeError(r.stderr.decode())

    def write(path, text):
        full = os.path.join(root, path)
        os.makedirs(os.path.dirname(full), exist_ok=True)
        with open(full, 'w', encoding='utf-8', newline='\n') as f:
            f.write(text)

    sink = []
    quiet = sink.append
    # The scratch repository lends L13 another lane's file, as Phase 5 did: L13 runs alone for the self-test.
    lends_before = set(LENDS_LANE_FILES)
    LENDS_LANE_FILES.clear()
    LENDS_LANE_FILES.add('L13')
    try:
        run('init', '-q', '-b', 'rewrite')
        run('config', 'user.email', 'lane-check-self-test')
        run('config', 'user.name', 'lane_check self-test')
        files = {
            'Game/Sites/Claims.cs': 'L2', 'Game/Sites/Claims.Lifecycle.cs': 'L2', 'Game/Social/Groups.cs': 'L1a',
            'Game/Social/Chat.cs': 'L1b', 'Game/Entities/Player.cs': 'core', 'Protocol/Messages/Claims/ClaimsRequest.cs': 'L2',
            'Protocol/Messages/Groups/GroupInvite.cs': 'L1a', 'GlobalUsings.cs': 'core',
            'LandmarkEmulator.Tests/Architecture/raw-entry-points.txt': 'core',
            'LandmarkEmulator.Tests/Golden/Handlers/0x00F9-Claims.txt': 'L2',
            'LandmarkEmulator.Tests/Golden/Handlers/0x00F9-Claims-L8.txt': 'L8',
            'LandmarkEmulator.Tests/Golden/Packets/Claims/README.L2.md': 'L2',
            'LandmarkEmulator.Tests/Golden/Packets/Claims/L2-World.hex': 'L2',
            'LandmarkEmulator.Tests/Golden/Packets/README.md': 'core',
            'LandmarkEmulator.Tests/Golden/Packets/README.L2.md': 'L2',
            'LandmarkEmulator.Tests/Golden/Definitions/Tables/Fixtures/Props.textProps.txt': 'L3',
            'LandmarkEmulator.Tests/Golden/Handlers/PreDispatch.txt': 'core',
            'LandmarkEmulator.Tests/Support/FakeWorld.cs': 'core', 'LandmarkEmulator.Tests/Rules/ClaimTests.cs': 'L2',
            'LandmarkEmulator.WorldServer/Game/Content/Defs.cs': 'TrackD',
            'LandmarkEmulator.WorldServer/Game/Content/Defs.L8.cs': 'L8',
            'data/definitions/items/captured.json': 'L5',
            'Host/HostedService.cs': 'core', 'Host/Program.cs': 'core', 'Db/Migrations/Init.cs': 'core',
            'Game/Social/Friends.cs': 'L1a', 'Game/Sites/README.md': 'L2', 'Game/Social/README.md': 'L1a',
            'LandmarkEmulator.Tests/Golden/Sweep/0x00F9-ClaimsBase.txt': 'L2',
        }
        for p in files:
            write(p, '// %s\n' % p)
        write('Protocol/Messages/Claims/ClaimsRequest.cs', 'public sealed class ClaimsRequest { }\n')
        write('Protocol/Messages/Groups/GroupInvite.cs', 'public sealed class GroupInvite { }\n')
        write('LandmarkEmulator.Tests/Architecture/raw-entry-points.txt', '# header\n\nL1a x 3\n\nL2 x 5\n')
        sweep = 'LandmarkEmulator.Tests/Golden/Sweep/0x00F9-ClaimsBase.txt'
        sweep_text = ('# Sub sweep of family 0x00F9\n0x01 empty: A 0 B 0 | log D1\n0x01 zero64: A 1 B 0 | log D1\n  A F90001\n'
                      '0x41 empty: A 0 B 0 | thrown ArgumentException x1 | log D1 E1\n0x41 zero64: A 0 B 0 | log D1\n')
        write(sweep, sweep_text)
        write('LandmarkEmulator.Tests/Golden/Handlers/0x00F9-Claims.txt',
              '# header\nClaims 0xF9 sub 0x1 | 0xF90001 ClaimsA | message ZoneMessage() | ClaimsRequest : IReadable\n')
        # L8's slice also holds a line of L2's legacy ClaimsRequest (as L3's PlayerUpdate slice held L10's retired
        # PlayerUpdateSetEnabledRequest): L2 may remove it when it deletes the model (check_retired_lines).
        write('LandmarkEmulator.Tests/Golden/Handlers/0x00F9-Claims-L8.txt',
              '# header\nClaims 0xF9 sub 0x41 | 0xF90041 ClaimsB | message ZoneMessage() | ClaimsB : IReadable\n'
              'Claims 0xF9 sub 0x42 | 0xF90042 ClaimsC | message ZoneMessage() | ClaimsRequest : IReadable\n')
        lanes = ['path\tlane', 'notes/\t*', 'Protocol/Messages/Claims/\tL2,L8', 'LandmarkEmulator.Tests/Golden/Handlers/\t*',
                 'LandmarkEmulator.Tests/Golden/Parser/\t*', 'LandmarkEmulator.Tests/Golden/Packets/Claims/\tL2,L8',
                 'LandmarkEmulator.Tests/Golden/Definitions/Tables/Fixtures/\tL3',
                 'LandmarkEmulator.Tests/Golden/Definitions/Tables/Sites/\tL2',
                 'data/definitions/\t*', 'Db/\t*']
        lanes += ['%s\t%s' % (p, l) for p, l in files.items()]
        lanes += ['tools/refactor/lanes.tsv\tcore', 'tools/refactor/packet-owners.tsv\tcore', EXCEPTIONS_TSV + '\tcore']
        write(LANES_TSV, '\n'.join(lanes) + '\n')
        write(EXCEPTIONS_TSV, '# header\nlane\tpath\treason\nTrackD\tHost/HostedService.cs\tS7: the seeder\n'
                              'L13\tGame/Social/Friends.cs\tL13 Command 0x1E end to end\n'
                              'TrackD\tDb/Migrations/\tS7: the migrations\n')
        write(OWNERS_TSV, 'base\tfamily\tsub\tname\tdir\towner\tsource\tfiles\n'
                          '0xF9\tClaims\t*\t\t*\tL2\tfamily\tGame/Sites/Claims.cs\n'
                          '0xF9\tClaims\t0x1\tA\tS>C\tL2\tclient\tGame/Sites/Claims.cs\n'
                          '0xF9\tClaims\t0x41\tB\tC>S\tL8\tclient\t\n')
        run('add', '-A')
        run('commit', '-q', '-m', 'base')

        expect('coverage passes on the base', coverage(root, quiet), 0)

        def case(name, want, actions, lane='L2'):
            run('checkout', '-q', '-B', 'rw/test', 'rewrite')
            actions()
            run('add', '-A')
            run('commit', '-q', '--allow-empty', '-m', name)
            expect(name, check_lane(root, lane, 'rewrite', 'HEAD', quiet), want)
            run('checkout', '-q', 'rewrite')

        case('own file edited', 0, lambda: write('Game/Sites/Claims.cs', '// changed\n'))
        case('another lane\'s file edited', 1, lambda: write('Game/Social/Groups.cs', '// changed\n'))
        case('core file edited', 1, lambda: write('Game/Entities/Player.cs', '// changed\n'))
        case('the lane table edited', 1, lambda: write(LANES_TSV, show(root, None, LANES_TSV) + 'x\tL2\n'))
        case('file added in an own folder', 0, lambda: write('Game/Sites/SiteRules.cs', '//\n'))
        case('file added in a new folder below an own folder', 0, lambda: write('Game/Sites/Upkeep/Letters.cs', '//\n'))
        case('file added in another lane\'s folder', 1, lambda: write('Game/Entities/Site.cs', '//\n'))
        case('file added by a folder rule', 0, lambda: write('Protocol/Messages/Claims/ClaimsReply.cs', '//\n'))
        case('folder rule of other lanes', 1, lambda: write('Protocol/Messages/Claims/X.cs', '//\n'), lane='L1a')
        case('core-named file added in an own folder', 1, lambda: write('Game/Sites/GlobalUsings.cs', '//\n'))
        case('own note added', 0, lambda: write('notes/L2.md', '- note\n'))
        case('another lane\'s note added', 1, lambda: write('notes/L3.md', '- note\n'))
        case('own FakeWorld reset added', 0, lambda: write('LandmarkEmulator.Tests/Support/FakeWorld.L2.cs', '//\n'))
        case('own part of the Defs facade added', 0, lambda: write(DEFS_PART % 'L2', '//\n'))
        case('a Defs part named for another lane added', 1, lambda: write(DEFS_PART % 'L3', '//\n'))
        case('another lane\'s Defs part edited', 1, lambda: write(DEFS_PART % 'L8', '// changed\n'))
        case('the Defs main file edited', 1, lambda: write('LandmarkEmulator.WorldServer/Game/Content/Defs.cs', '// x\n'))
        case('own pending list of new kinds added', 0, lambda: write(PENDING_LIST % 'L2', 'claim-rules\n'))
        case('another lane\'s pending list added', 1, lambda: write(PENDING_LIST % 'L3', 'claim-rules\n'))
        case('a definition file added by the folder rule', 0, lambda: write('data/definitions/sites/claim-rules.json', '{}\n'))
        case('a definition file added to another lane\'s kind folder', 1,
             lambda: write('data/definitions/items/extra.json', '{}\n'))
        case('a file added beside its Defs part (Track D\'s folder)', 1,
             lambda: write('LandmarkEmulator.WorldServer/Game/Content/Other.cs', '//\n'), lane='L8')

        def move_own():
            run('mv', 'Game/Sites/Claims.Lifecycle.cs', 'Game/Sites/ClaimLifecycle.cs')
        case('own file moved inside its folder', 0, move_own)

        def delete_own():
            run('rm', '-q', 'Game/Sites/Claims.Lifecycle.cs')
        case('own file deleted', 0, delete_own)

        def move_out():
            run('mv', 'Game/Sites/Claims.Lifecycle.cs', 'Game/Entities/ClaimLifecycle.cs')
        case('own file moved into a core folder', 1, move_out)
        case('own ratchet line lowered', 0, lambda: write('LandmarkEmulator.Tests/Architecture/raw-entry-points.txt',
                                                          '# header\n\nL1a x 3\n\nL2 x 4\n'))
        case('another lane\'s ratchet line lowered', 1, lambda: write(
            'LandmarkEmulator.Tests/Architecture/raw-entry-points.txt', '# header\n\nL1a x 2\n\nL2 x 5\n'))
        case('ratchet header edited', 1, lambda: write('LandmarkEmulator.Tests/Architecture/raw-entry-points.txt',
                                                       '# new header\n\nL1a x 3\n\nL2 x 5\n'))
        # A lane that runs alone (LENDS_LANE_FILES, L13 here) may lower or remove another lane's ratchet line, never raise
        # or add one (Phase 5 core step 4).
        entries = 'LandmarkEmulator.Tests/Architecture/raw-entry-points.txt'
        case('another lane\'s ratchet line lowered by a lent lane', 0,
             lambda: write(entries, '# header\n\nL1a x 2\n\nL2 x 5\n'), lane='L13')
        case('another lane\'s ratchet line removed by a lent lane', 0,
             lambda: write(entries, '# header\n\n\nL2 x 5\n'), lane='L13')
        case('another lane\'s ratchet line raised by a lent lane', 1,
             lambda: write(entries, '# header\n\nL1a x 4\n\nL2 x 5\n'), lane='L13')
        case('another lane\'s ratchet line added by a lent lane', 1,
             lambda: write(entries, '# header\n\nL1a x 3\nL1a y 1\n\nL2 x 5\n'), lane='L13')
        case('ratchet header edited by a lent lane', 1,
             lambda: write(entries, '# new header\n\nL1a x 3\n\nL2 x 5\n'), lane='L13')
        # An allow-list line has its reason after the count (Phase 6): a lent lane may lower the count and reword the
        # reason, never raise it.
        case('another lane\'s allow-list line lowered by a lent lane, reason after the count', 0,
             lambda: write(entries, '# header\n\nL1a x 2  decision: the reason, reworded\n\nL2 x 5\n'), lane='L13')
        case('another lane\'s allow-list line raised by a lent lane, reason after the count', 1,
             lambda: write(entries, '# header\n\nL1a x 4  decision: the reason\n\nL2 x 5\n'), lane='L13')
        expect('ratchet_key: the count before a reason (raw-packet-allowlist.txt)',
               0 if ratchet_key('L11  Game/World/Caves.cs  bitconverter-read  10  format: 3 pieces') == (
                   ('L11', 'Game/World/Caves.cs', 'bitconverter-read'), 10) else 1, 0)
        expect('ratchet_key: the count before a reason (game-worldsession-allowlist.txt)',
               0 if ratchet_key('core Game/Entities/Player.cs 3 the player\'s connection') == (
                   ('core', 'Game/Entities/Player.cs'), 3) else 1, 0)
        expect('ratchet_key: a count at the end (<lane> <kind> <count>)',
               0 if ratchet_key('L1a x 3') == (('L1a', 'x'), 3) else 1, 0)
        expect('ratchet_key: no count (raw-entry-allowlist.txt)',
               0 if ratchet_key('L12  Telemetry.Record  session-bytes  decision: 2 reasons')[1] is None else 1, 0)
        # Another lane's sub-sweep golden: only the cases of the subs the lane owns (Phase 5 core step 4).
        case('the cases of its own sub in another lane\'s sweep golden changed', 0, lambda: write(sweep, sweep_text.replace(
            '0x41 empty: A 0 B 0 | thrown ArgumentException x1 | log D1 E1', '0x41 empty: A 0 B 0 | log D1 W1')), lane='L8')
        case('a packet line under its own sub\'s case added', 0, lambda: write(sweep, sweep_text.replace(
            '0x41 zero64: A 0 B 0 | log D1\n', '0x41 zero64: A 1 B 0 | log D1\n  A F94100\n')), lane='L8')
        case('a case of a sub it does not own in another lane\'s sweep golden changed', 1, lambda: write(sweep, sweep_text.replace(
            '  A F90001', '  A F90002')), lane='L8')
        case('the header of another lane\'s sweep golden changed', 1, lambda: write(sweep, sweep_text.replace(
            '0x00F9', '0x00F9 ClaimsBase')), lane='L8')
        case('a sweep golden of a family it owns no sub of changed', 1, lambda: write(sweep, sweep_text.replace(
            '0x41 zero64: A 0 B 0', '0x41 zero64: A 2 B 0')), lane='L1a')
        case('its own sweep golden changed anywhere', 0, lambda: write(sweep, sweep_text.replace('A F90001', 'A F90009')))

        # lane-exceptions.tsv: Track D's core files and folders; reserved for it.
        case('an excepted core file edited by its lane', 0, lambda: write('Host/HostedService.cs', '// seeded\n'), lane='TrackD')
        case('an excepted core file edited by another lane', 1, lambda: write('Host/HostedService.cs', '// x\n'))
        case('a file added in an excepted folder by its lane', 0, lambda: write('Db/Migrations/Next.cs', '//\n'), lane='TrackD')
        case('a file added in an excepted folder by another lane', 1, lambda: write('Db/Migrations/Next.cs', '//\n'))
        case('a file added beside the excepted folder by a folder rule', 0, lambda: write('Db/Other.cs', '//\n'))
        case('a core file in an excepted folder edited (a folder row only adds)', 1,
             lambda: write('Db/Migrations/Init.cs', '// x\n'), lane='TrackD')
        case('another core file edited by the excepted lane', 1, lambda: write('Host/Program.cs', '// x\n'), lane='TrackD')
        case('the exceptions table edited by a lane', 1, lambda: write(EXCEPTIONS_TSV, '# x\n'), lane='TrackD')
        # A lane that runs alone (L13) may be lent another lane's file; that lane is refused it while the row stands.
        case('a lent lane file edited by L13', 0, lambda: write('Game/Social/Friends.cs', '// L13\n'), lane='L13')
        case('a lent lane file edited by its own lane', 1, lambda: write('Game/Social/Friends.cs', '// x\n'), lane='L1a')

        handlers = 'LandmarkEmulator.Tests/Golden/Handlers/'
        case('handler table of its own family edited', 0, lambda: write(
            handlers + '0x00F9-Claims.txt', '# header\nClaims 0xF9 sub 0x2 ToClient | - | message ZoneMessage() | X\n'))
        case('another lane\'s slice of its family edited', 1, lambda: write(
            handlers + '0x00F9-Claims-L8.txt', '# header\n'))
        case('the core pre-dispatch table edited', 1, lambda: write(handlers + 'PreDispatch.txt', '# x\n'))
        # Retiring a model (Phase 5 core step 5): its line may leave another lane's slice with the model's file, nothing
        # else there may change.
        slice_l8 = handlers + '0x00F9-Claims-L8.txt'
        retired = '# header\nClaims 0xF9 sub 0x41 | 0xF90041 ClaimsB | message ZoneMessage() | ClaimsB : IReadable\n'

        def retire(text):
            def act():
                run('rm', '-q', 'Protocol/Messages/Claims/ClaimsRequest.cs')
                write(slice_l8, text)
            return act
        case('a retired model\'s line removed from another lane\'s slice', 0, retire(retired))
        case('a model\'s line removed from another lane\'s slice, the model kept', 1, lambda: write(slice_l8, retired))
        case('a retired model\'s line removed with another line of the slice', 1, retire('# header\n'))
        case('a line added to another lane\'s slice by a retiring lane', 1, retire(retired + 'Claims 0xF9 sub 0x43 | x\n'))
        case('handler-table slice of its own added', 0, lambda: write(handlers + '0x0013-Chat-L2.txt', '# x\n'))
        case('handler-table slice named for another lane added', 1, lambda: write(
            handlers + '0x0013-Chat-L3.txt', '# x\n'))
        case('handler table of another lane\'s family added', 1, lambda: write(
            handlers + '0x00F8-Mail.txt', '# x\n'), lane='L8')

        parser = 'LandmarkEmulator.Tests/Golden/Parser/'
        case('parser golden of its own family added', 0, lambda: write(parser + '0x00F9-Claims.txt', '# x\n'))
        case('parser golden slice named for another lane added', 1, lambda: write(parser + '0x00F9-Claims-L8.txt', '# x\n'))
        case('parser golden of another lane\'s family added', 1, lambda: write(parser + '0x00F9-Claims.txt', '# x\n'),
             lane='L8')

        # Golden files named for a lane (GOLDEN_LANE_FILE) and shared golden folders.
        claims = 'LandmarkEmulator.Tests/Golden/Packets/Claims/'
        case('own README slice in a shared golden folder edited', 0, lambda: write(claims + 'README.L2.md', '# x\n'))
        case('own lane-prefixed golden added in a shared folder', 0, lambda: write(claims + 'L2-World-More.hex', '00\n'))
        case('a README slice named for another lane added', 1, lambda: write(claims + 'README.L8.md', '# x\n'))
        case('a golden prefixed with another lane added', 1, lambda: write(claims + 'L8-World.hex', '00\n'))
        case('a README.md added in a shared golden folder', 1, lambda: write(claims + 'README.md', '# x\n'))
        case('its own index part of Golden/Packets edited', 0,
             lambda: write('LandmarkEmulator.Tests/Golden/Packets/README.L2.md', '# x\n'))
        case('its own index part of Golden/Packets added', 0,
             lambda: write('LandmarkEmulator.Tests/Golden/Packets/README.L8.md', '# x\n'), lane='L8')
        case('a file added beside its index part (the folder stays core)', 1,
             lambda: write('LandmarkEmulator.Tests/Golden/Packets/Other.txt', '# x\n'))
        # Golden/Definitions/Tables: one folder rule per module folder (no '*').
        tables = 'LandmarkEmulator.Tests/Golden/Definitions/Tables/'
        case('an S0 golden in its module folder', 0, lambda: write(tables + 'Sites/Claims.rules.txt', '# x\n'))
        case('an S0 golden in another lane\'s module folder', 1, lambda: write(tables + 'Fixtures/Claims.rules.txt', '# x\n'))
        case('an S0 golden in a module folder with no rule', 1, lambda: write(tables + 'Nowhere/X.txt', '# x\n'))

        # The lanes' own packet-owner rows (packet-owners.d/<lane>.tsv).
        header = 'base\tfamily\tsub\tname\tdir\towner\tsource\tfiles\n'

        def owners_d(lane_file, *rows):
            return lambda: write(OWNER_FILE % lane_file, header + ''.join(r + '\n' for r in rows))
        case('own packet-owner rows added', 0, owners_d('L2', '0xF9\tClaims\t0x2\tB2\tS>C\tL2\tserver\tGame/Sites/Claims.cs'))
        case('own packet-owner rows for a sub of another lane\'s family it owns a row of', 0,
             owners_d('L8', '0xF9\tClaims\t0x42\tC\tC>S\tL8\tserver\t'), lane='L8')
        case('packet-owner rows for a family the lane owns no row of', 1,
             owners_d('L1a', '0xF9\tClaims\t0x3\tD\tS>C\tL1a\tserver\t'), lane='L1a')
        case('another lane\'s packet-owner file added', 1, owners_d('L8', '0xF9\tClaims\t0x42\tC\tC>S\tL8\tserver\t'))
        case('a row of another owner in its packet-owner file', 1, owners_d('L2', '0xF9\tClaims\t0x2\tB2\tS>C\tL8\tserver\t'))
        case('a family row in its packet-owner file', 1, owners_d('L2', '0xF9\tClaims\t*\t\t*\tL2\tfamily\t'))
        case('a row the main packet table already has', 1, owners_d('L2', '0xF9\tClaims\t0x1\tA\tS>C\tL2\tclient\t'))
        case('a sub another lane owns in the other direction', 1, owners_d('L2', '0xF9\tClaims\t0x41\tB\tS>C\tL2\tserver\t'))
        case('its packet-owner rows name an untracked file', 1,
             owners_d('L2', '0xF9\tClaims\t0x2\tB2\tS>C\tL2\tserver\tGame/Sites/Missing.cs'))
        case('a packet-owner row listed twice in its file', 1, owners_d(
            'L2', '0xF9\tClaims\t0x2\tB2\tS>C\tL2\tserver\t', '0xF9\tClaims\t0x2\tB2\tS>C\tL2\tserver\t'))
        # The lanes' allow-lists of real subs (SERVER_SUBS).
        subs_header = 'base\tsub\tdir\tevidence\n'

        def server_subs(lane_file, *rows):
            return lambda: write(SERVER_SUBS % lane_file, subs_header + ''.join(r + '\n' for r in rows))
        case('own server-subs row for a base it owns', 0, server_subs('L2', '0xF9\t0x10\tS>C\tGame/Sites/Claims.cs Send'))
        case('server-subs row for a sub of another lane\'s family it owns a row of', 0,
             server_subs('L8', '0xF9\t0x7E\tC>S\tGame/Economy/X.cs Read'), lane='L8')
        case('server-subs row for a base the lane owns no row of', 1,
             server_subs('L1a', '0xF9\t0x10\tS>C\tGame/Social/X.cs Send'), lane='L1a')
        case('another lane\'s server-subs file added', 1, server_subs('L8', '0xF9\t0x7E\tC>S\tx'))
        case('a malformed server-subs row', 1, server_subs('L2', '0xF9\t0x10\tboth\tx'))
        case('a server-subs row without evidence', 1, server_subs('L2', '0xF9\t0x10\tS>C\t'))
        # The other lane-named paths: the S0 list part, the client-table fixtures and row types.
        case('own part of the model round-trip lists added', 0,
             lambda: write('LandmarkEmulator.Tests/Packets/ModelRoundTripTests.L2.cs', '//\n'))
        case('another lane\'s part of the model round-trip lists added', 1,
             lambda: write('LandmarkEmulator.Tests/Packets/ModelRoundTripTests.L3.cs', '//\n'))
        case('own part of the S0 table list added', 0,
             lambda: write('LandmarkEmulator.Tests/Definitions/StaticTableGoldenTests.L2.cs', '//\n'))
        case('another lane\'s part of the S0 table list added', 1,
             lambda: write('LandmarkEmulator.Tests/Definitions/StaticTableGoldenTests.L3.cs', '//\n'))
        case('own client-table fixture added', 0, lambda: write('LandmarkEmulator.Tests/Data/ClientTables/L2/Sites.txt', '#*ID^\n'))
        case('a client-table fixture in another lane\'s folder', 1,
             lambda: write('LandmarkEmulator.Tests/Data/ClientTables/L3/Sites.txt', '#*ID^\n'))
        case('a client-table fixture in the core folder', 1,
             lambda: write('LandmarkEmulator.Tests/Data/ClientTables/core/Sites.txt', '#*ID^\n'))
        case('own client-table row type added', 0, lambda: write('LandmarkEmulator.Definitions/ClientTables/L2/SiteRow.cs', '//\n'))
        case('a row type in another lane\'s folder', 1,
             lambda: write('LandmarkEmulator.Definitions/ClientTables/L3/SiteRow.cs', '//\n'))
        run('checkout', '-q', '-B', 'rw/own', 'rewrite')
        owners_d('L2', '0xF9\tClaims\t0x2\tB2\tS>C\tL2\tserver\tGame/Sites/Claims.cs')()
        expect('coverage: a lane\'s packet-owner file', coverage(root, quiet), 0)
        owners_d('L8', '0xF9\tClaims\t0x2\tB2\tS>C\tL8\tserver\t')()
        expect('coverage: one row in two lanes\' packet-owner files', coverage(root, quiet), 1)
        os.remove(os.path.join(root, OWNER_FILE % 'L8'))
        write(OWNERS_DIR + '/X9.tsv', header)
        expect('coverage: a packet-owner file of no lane', coverage(root, quiet), 1)
        os.remove(os.path.join(root, OWNERS_DIR + '/X9.tsv'))
        owners_d('L1a', '0xF9\tClaims\t0x3\tD\tS>C\tL1a\tserver\t')()
        expect('coverage: packet-owner rows for a family the lane owns no row of', coverage(root, quiet), 1)
        shutil.rmtree(os.path.join(root, OWNERS_DIR))
        server_subs('L2', '0xF9\t0x10\tS>C\tGame/Sites/Claims.cs Send')()
        expect('coverage: a lane\'s server-subs file', coverage(root, quiet), 0)
        server_subs('X9', '0xF9\t0x10\tS>C\tx')()
        expect('coverage: a server-subs file of no lane', coverage(root, quiet), 1)
        os.remove(os.path.join(root, SERVER_SUBS % 'X9'))
        server_subs('L1a', '0xF9\t0x10\tS>C\tx')()
        expect('coverage: server-subs rows for a base the lane owns no row of', coverage(root, quiet), 1)
        shutil.rmtree(os.path.join(root, SERVER_SUBS_DIR))
        run('checkout', '-q', '-f', 'rewrite')

        # Coverage failures: an unlisted file, a row of a missing file, a duplicate packet row, an absolute path.
        run('checkout', '-q', '-B', 'rw/cov', 'rewrite')
        write('Game/Sites/Unlisted.cs', '//\n')
        run('add', '-A')
        expect('coverage: unlisted file', coverage(root, quiet), 1)
        run('rm', '-q', '--cached', 'Game/Sites/Unlisted.cs')
        os.remove(os.path.join(root, 'Game/Sites/Unlisted.cs'))
        run('rm', '-q', 'Game/Social/Chat.cs')
        expect('coverage: row of a missing file', coverage(root, quiet), 1)
        run('checkout', '-q', '-f', 'rewrite')
        with open(os.path.join(root, OWNERS_TSV), 'a', encoding='utf-8', newline='\n') as f:
            f.write('0xF9\tClaims\t0x1\tA\tS>C\tL3\tclient\t\n')
        expect('coverage: packet row listed twice', coverage(root, quiet), 1)
        run('checkout', '-q', '-f', 'rewrite')
        with open(os.path.join(root, LANES_TSV), 'a', encoding='utf-8', newline='\n') as f:
            f.write('/abs/path.cs\tL2\n')
        expect('coverage: absolute path', coverage(root, quiet), 1)
        run('checkout', '-q', '-f', 'rewrite')
        with open(os.path.join(root, EXCEPTIONS_TSV), 'a', encoding='utf-8', newline='\n') as f:
            f.write('TrackD\tGame/Sites/Claims.cs\tnot a core file\n')
        expect('coverage: an exception for a lane\'s file', coverage(root, quiet), 1)
        run('checkout', '-q', '-f', 'rewrite')
        with open(os.path.join(root, EXCEPTIONS_TSV), 'a', encoding='utf-8', newline='\n') as f:
            f.write('TrackD\tHost/Missing.cs\tno such file\n')
        expect('coverage: an exception for a missing file', coverage(root, quiet), 1)
        run('checkout', '-q', '-f', 'rewrite')
        with open(os.path.join(root, EXCEPTIONS_TSV), 'a', encoding='utf-8', newline='\n') as f:
            f.write('core\tHost/Program.cs\tcore is no work lane\n')
        expect('coverage: an exception for core', coverage(root, quiet), 1)
        run('checkout', '-q', '-f', 'rewrite')
        LENDS_LANE_FILES.discard('L13')
        expect('coverage: a lent lane file once its lane no longer runs alone', coverage(root, quiet), 1)
        LENDS_LANE_FILES.add('L13')
        with open(os.path.join(root, LANES_TSV), 'a', encoding='utf-8', newline='\n') as f:
            f.write('LandmarkEmulator.Tests/Golden/Packets/Claims/L8-Other.hex\tL2\n')
        write('LandmarkEmulator.Tests/Golden/Packets/Claims/L8-Other.hex', '00\n')
        run('add', '-A')
        expect('coverage: a golden named for a lane owned by another', coverage(root, quiet), 1)
        run('reset', '-q', '--hard')
        run('checkout', '-q', '-f', 'rewrite')
        # Uncommitted edits outside the lane: warnings, the exit code unchanged.
        run('checkout', '-q', '-B', 'rw/warn', 'rewrite')
        write('Game/Sites/Claims.cs', '// committed\n')
        run('add', '-A')
        run('commit', '-q', '-m', 'lane work')
        write('Game/Social/Groups.cs', '// stray\n')
        write('Game/Entities/Stray.cs', '// stray\n')
        lines = []
        expect('uncommitted edits outside the lane: exit 0', check_lane(root, 'L2', 'rewrite', 'HEAD', lines.append), 0)
        expect('uncommitted edits outside the lane: two warnings', 0 if sum(l.startswith('WARNING ') for l in lines) == 2 else 1, 0)
        run('checkout', '-q', '-f', 'rewrite')
        run('clean', '-q', '-f')
        # --record: the rows a merged lane branch needs.
        run('checkout', '-q', '-B', 'rw/rec', 'rewrite')
        write('Game/Sites/SiteRules.cs', '//\n')
        run('mv', 'Game/Sites/Claims.Lifecycle.cs', 'Game/Sites/ClaimLifecycle.cs')
        run('add', '-A')
        run('commit', '-q', '-m', 'lane work')
        run('checkout', '-q', 'rewrite')
        run('merge', '-q', '--no-ff', '-m', 'merge', 'rw/rec')
        expect('coverage fails after the merge before --record', coverage(root, quiet), 1)
        record(root, 'L2', 'rewrite~1', 'rw/rec', True, quiet)
        expect('coverage passes after --record --write', coverage(root, quiet), 0)
        table = Lanes(show(root, None, LANES_TSV))
        expect('--record keeps a moved file\'s lane', 0 if table.files.get('Game/Sites/ClaimLifecycle.cs') == 'L2' else 1, 0)
        # --record prunes a deleted file from the packet-owner files column (and renames a moved one).
        run('add', '-A')
        run('commit', '-q', '-m', 'record')
        run('checkout', '-q', '-B', 'rw/del', 'rewrite')
        run('rm', '-q', 'Game/Sites/Claims.cs')
        write('Game/Sites/Claims2.cs', '// x\n')
        run('add', '-A')
        run('commit', '-q', '-m', 'delete')
        run('checkout', '-q', 'rewrite')
        run('merge', '-q', '--no-ff', '-m', 'merge', 'rw/del')
        expect('coverage fails while packet-owners.tsv names a deleted file', coverage(root, quiet), 1)
        record(root, 'L2', 'rewrite~1', 'rw/del', True, quiet)
        expect('coverage passes after --record prunes the files column', coverage(root, quiet), 0)
        expect('--record leaves the other rows', 0 if 'Game/Sites/Claims.cs' not in show(root, None, OWNERS_TSV)
               and show(root, None, OWNERS_TSV).count('\n') == 4 else 1, 0)
        # --record pairs a delete and an add of one file name as a move (git sees no rename when the content changed).
        run('add', '-A')
        run('commit', '-q', '--allow-empty', '-m', 'record')
        write(OWNERS_TSV, show(root, None, OWNERS_TSV).replace('0x41\tB\tC>S\tL8\tclient\t', '0x41\tB\tC>S\tL8\tclient\tGame/Sites/SiteRules.cs'))
        run('add', '-A')
        run('commit', '-q', '-m', 'name SiteRules.cs')
        run('checkout', '-q', '-B', 'rw/pair', 'rewrite')
        run('rm', '-q', 'Game/Sites/SiteRules.cs')
        write('Game/Social/SiteRules.cs', '// SiteRules.cs: rewritten on the way, so git sees no rename.\nnamespace Social { }\n')
        run('add', '-A')
        run('commit', '-q', '-m', 'move with changes')
        run('checkout', '-q', 'rewrite')
        run('merge', '-q', '--no-ff', '-m', 'merge', 'rw/pair')
        record(root, 'L1a', 'rewrite~1', 'rw/pair', True, quiet)
        paired = Lanes(show(root, None, LANES_TSV))
        expect('--record pairs a delete and an add of one name as a move (keeps the lane)',
               0 if paired.files.get('Game/Social/SiteRules.cs') == 'L2' and 'Game/Sites/SiteRules.cs' not in paired.files else 1, 0)
        expect('--record renames a paired move in the files column',
               0 if 'Game/Social/SiteRules.cs' in show(root, None, OWNERS_TSV) and 'Game/Sites/SiteRules.cs' not in show(root, None, OWNERS_TSV) else 1, 0)
        expect('coverage passes after a paired move', coverage(root, quiet), 0)
        # No cross-folder pairing of a common name (Phase 5 core step 4): one deleted README.md and an unrelated new one
        # elsewhere stay a delete and an add, since other README.md files exist; the same parent folder name pairs.
        run('add', '-A')
        run('commit', '-q', '--allow-empty', '-m', 'record')
        run('checkout', '-q', '-B', 'rw/readme', 'rewrite')
        run('rm', '-q', 'Game/Sites/README.md')
        write('Game/Fixtures/README.md', '# Fixtures: a new folder\n')
        run('add', '-A')
        run('commit', '-q', '-m', 'unrelated READMEs')
        run('checkout', '-q', 'rewrite')
        run('merge', '-q', '--no-ff', '-m', 'merge', 'rw/readme')
        record(root, 'L3', 'rewrite~1', 'rw/readme', True, quiet)
        readme = Lanes(show(root, None, LANES_TSV))
        expect('--record does not pair a common name across folders',
               0 if readme.files.get('Game/Fixtures/README.md') == 'L3' and 'Game/Sites/README.md' not in readme.files else 1, 0)
        run('add', '-A')
        run('commit', '-q', '--allow-empty', '-m', 'record')
        run('checkout', '-q', '-B', 'rw/readme2', 'rewrite')
        run('rm', '-q', 'Game/Social/README.md')
        write('Old/Social/README.md', '# Social, moved under Old/ and rewritten\n')
        run('add', '-A')
        run('commit', '-q', '-m', 'folder move')
        run('checkout', '-q', 'rewrite')
        run('merge', '-q', '--no-ff', '-m', 'merge', 'rw/readme2')
        record(root, 'L3', 'rewrite~1', 'rw/readme2', True, quiet)
        readme = Lanes(show(root, None, LANES_TSV))
        expect('--record pairs a common name with the same parent folder name',
               0 if readme.files.get('Old/Social/README.md') == 'L1a' and 'Game/Social/README.md' not in readme.files else 1, 0)
        expect('coverage passes after the README cases', coverage(root, quiet), 0)
        # --record renames a moved lent file's lane-exceptions.tsv row and prunes a deleted one (Phase 5 core step 4).
        run('add', '-A')
        run('commit', '-q', '--allow-empty', '-m', 'record')
        run('checkout', '-q', '-B', 'rw/lent', 'rewrite')
        os.makedirs(os.path.join(root, 'Host/Start'), exist_ok=True)
        run('mv', 'Host/HostedService.cs', 'Host/Start/HostedService.cs')
        run('rm', '-q', 'Game/Social/Friends.cs')
        run('commit', '-q', '-m', 'move and delete lent files')
        run('checkout', '-q', 'rewrite')
        run('merge', '-q', '--no-ff', '-m', 'merge', 'rw/lent')
        expect('coverage fails while lane-exceptions.tsv names moved and deleted files', coverage(root, quiet), 1)
        record(root, 'TrackD', 'rewrite~1', 'rw/lent', True, quiet)
        lent = Exceptions(show(root, None, EXCEPTIONS_TSV))
        expect('--record renames a moved lent file and prunes a deleted one in lane-exceptions.tsv',
               0 if lent.files.get('Host/Start/HostedService.cs', ('',))[0] == 'TrackD' and 'Host/HostedService.cs' not in lent.files
               and 'Game/Social/Friends.cs' not in lent.files and [f for f, _, _ in lent.folders] == ['Db/Migrations/'] else 1, 0)
        expect('coverage passes after --record fixes lane-exceptions.tsv', coverage(root, quiet), 0)
        # --record keeps the row a branch gave its own moved file (Phase 6: the W3-8 merge's moved L12 file had become
        # the --lane value, core, and was put back by hand).
        run('add', '-A')
        run('commit', '-q', '--allow-empty', '-m', 'record')
        run('checkout', '-q', '-B', 'rw/ownrow', 'rewrite')
        run('mv', 'Game/Sites/Claims2.cs', 'Game/Social/Claims2.cs')
        write(LANES_TSV, show(root, None, LANES_TSV).replace('Game/Sites/Claims2.cs\tL2\n', 'Game/Social/Claims2.cs\tL3\n'))
        run('add', '-A')
        run('commit', '-q', '-m', 'move with its own row')
        run('checkout', '-q', 'rewrite')
        run('merge', '-q', '--no-ff', '-m', 'merge', 'rw/ownrow')
        own_notes = []
        record(root, 'L2', 'rewrite~1', 'rw/ownrow', True, own_notes.append)
        own = Lanes(show(root, None, LANES_TSV))
        expect('--record keeps the lane a branch gave its own moved file',
               0 if own.files.get('Game/Social/Claims2.cs') == 'L3' and 'Game/Sites/Claims2.cs' not in own.files
               and not own_notes else 1, 0)
        expect('coverage passes after a branch moved its own row', coverage(root, quiet), 0)
        # The folder fallback for files the table does not list (the tests' Lanes.cs has the same rule).
        expect('fallback: same stem', 0 if table.lane_of('Game/Sites/Claims.New.cs') == 'L2' else 1, 0)
        expect('fallback: folder majority', 0 if table.lane_of('Game/Social/Other.cs') == 'L1a' else 1, 0)
        expect('fallback: parent folder', 0 if table.lane_of('Game/Sites/Deep/More.cs') == 'L2' else 1, 0)
        expect('fallback: nothing above', 0 if table.lane_of('nowhere/x.cs') == 'core' else 1, 0)
        expect('fallback: a new folder with a one-lane folder row',
               0 if table.lane_of('LandmarkEmulator.Tests/Golden/Definitions/Tables/Sites/README.md') == 'L2' else 1, 0)
    finally:
        LENDS_LANE_FILES.clear()
        LENDS_LANE_FILES.update(lends_before)
        # git writes its object files read-only; Windows cannot delete those without the write bit.
        def writable(func, path, _):
            os.chmod(path, 0o700)
            func(path)
        if sys.version_info >= (3, 12):
            shutil.rmtree(root, onexc=writable)
        else:
            shutil.rmtree(root, onerror=writable)
    print('%d passed, %d failed' % (len(passed), len(failed)))
    return 1 if failed else 0


def main():
    ap = argparse.ArgumentParser(description=__doc__.split('\n')[0])
    ap.add_argument('--repo', default=os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))))
    ap.add_argument('--coverage', action='store_true')
    ap.add_argument('--stats', action='store_true')
    ap.add_argument('--markdown', action='store_true', help='with --stats: the table as Markdown')
    ap.add_argument('--lane')
    ap.add_argument('--base', default='rewrite')
    ap.add_argument('--head', default='HEAD')
    ap.add_argument('--record', action='store_true')
    ap.add_argument('--write', action='store_true')
    ap.add_argument('--self-test', action='store_true')
    a = ap.parse_args()
    try:
        if a.self_test:
            return self_test()
        if a.stats:
            rows = all_owner_rows(a.repo)
            stats(a.repo, Lanes(show(a.repo, None, LANES_TSV) or ''), rows, markdown=a.markdown)
            return 0
        if a.lane and a.record:
            return record(a.repo, a.lane, a.base, a.head, a.write)
        if a.lane:
            return check_lane(a.repo, a.lane, a.base, a.head)
        return coverage(a.repo)
    except TableError as e:
        print('ERROR ' + str(e))
        return 2


if __name__ == '__main__':
    sys.exit(main())

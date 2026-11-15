#!/usr/bin/env python3
"""il_moves.py: compares two IlCompare dumps of the world server "modulo the types that were split or merged"
(rewrite step H3a and later handler steps, docs/refactor-plan.md "Handlers").

When a class is split into several classes (MiscHandler into ZoneInHandler, AbilityHandler, ...) or several are
merged into one (PlayerHandler + parts of MiscHandler into PlayerUpdateHandler), every moved method keeps its body,
but IlCompare pairs methods by their declaring type, so it reports each one as removed from the old type and added to
a new one, and every caller of a moved member as changed. This script normalises both dumps so that exactly those
differences vanish:

* every type named in one --types group (the old types and the new ones, full names; nested types such as
  `MiscHandler/<>c__DisplayClass@HoldZoneIn_0` follow their outer type) becomes the same placeholder (`@G1`, `@G2`,
  ...), in the entry headers and in every instruction operand of the whole dump;
* entries are then paired by their normalised header. A method that only moved has one entry on each side with the
  same key, and its body must be identical; the report lists each such move with its old and new type.

Keys that several entries share after the normalisation are the per-type members a split multiplies: the type shape
(`<type>`: flags, fields), the member order (`<order>`), the static and instance constructors (the field initialisers,
e.g. each class's own logger) and the compiler's per-type closure caches (`<>c`). They cannot be paired one to one, so
the report prints all of them, both sides, for a reader to check. Every other entry of the dump must be identical.

When a method moves into another class under another name or signature (rewrite step H3b: a handler's body into a
game system, the handler kept as a one-line forwarder), --rename OLD=NEW rewrites the literal text OLD into NEW
everywhere in the base dump (headers and operands, longest OLD first, one pass) before the normalisation, so the old
body pairs with the new method and its old callers with the new calls. For an entry whose header a rename changed,
only the code is compared: its `flags`, `param` and `attr` lines (the handler attribute stays on the forwarder, a
dropped unused model parameter) are listed apart. A key only in new that is the original header of a renamed entry is
the forwarder left behind: listed with its body, not a failure. --any-logger makes every class's NLog `log` field one
name (each class keeps its own `GetCurrentClassLogger()`, which its static constructor shows). --review REGEX lists
the differing entries and the keys only in new whose key matches (a changed class's shape and member order, a new
class's static constructor) for a reader instead of failing on them.

Exit code 0 when every paired body is identical and no key is on one side only (the shared keys are listed for
review), 1 otherwise, 2 on bad arguments.

Usage (the dumps from `buildq.sh tool IlCompare <WorldServer.dll> --dump --report <file>`):
    python tools/refactor/il_moves.py <base-dump> <new-dump> [--types Old1,New1,New2 ...] [--rename OLD=NEW ...]
        [--any-logger] [--review REGEX ...] [--report out.md]
"""

import argparse
import difflib
import re
import sys


def read_dump(path):
    """The dump's entries in order: (header without the assembly prefix, body lines)."""
    entries, current = [], None
    with open(path, encoding='utf-8') as f:
        for line in f:
            line = line.rstrip('\n')
            if line.startswith('['):
                key = line.split('] ', 1)[1] if '] ' in line else line
                current = (key, [])
                entries.append(current)
            elif current is not None:
                current[1].append(line)
    return entries


META = ('flags:', 'param ', 'attr ')
LOGGER_RE = re.compile(r'NLog\.ILogger [\w.`/<>@]+::log\b')


def renamer(pairs):
    """A function that rewrites every OLD of --rename into its NEW in one pass, longest first (identity when none)."""
    if not pairs:
        return lambda text: text
    table = dict(pairs)
    pattern = re.compile('|'.join(re.escape(old) for old in sorted(table, key=len, reverse=True)))
    return lambda text: pattern.sub(lambda m: table[m.group(0)], text)


def normaliser(groups):
    """A function that replaces every type of a group with the group's placeholder, and one that names the raw type."""
    if not groups:
        return (lambda text: text), None
    pairs = []
    for n, group in enumerate(groups, 1):
        for name in group:
            pairs.append((name, f'@G{n}'))
    pairs.sort(key=lambda p: -len(p[0]))   # longest first, so a name never matches inside a longer one
    pattern = re.compile('(?:' + '|'.join(re.escape(name) for name, _ in pairs) + r')(?![\w.`])')
    table = dict(pairs)
    return lambda text: pattern.sub(lambda m: table[m.group(0)], text), pattern


def main():
    parser = argparse.ArgumentParser(description=__doc__.split('\n\n')[0])
    parser.add_argument('base')
    parser.add_argument('new')
    parser.add_argument('--types', action='append', default=[],
                        help='comma-separated full type names that become one (repeatable: one group each)')
    parser.add_argument('--rename', action='append', default=[], metavar='OLD=NEW',
                        help='literal text rewritten in the base dump before the normalisation (repeatable)')
    parser.add_argument('--any-logger', action='store_true', help="every class's NLog log field is one name")
    parser.add_argument('--review', action='append', default=[], metavar='REGEX',
                        help='differing keys / keys only in new that are listed for review, not failed (repeatable)')
    parser.add_argument('--report', help='write the Markdown report here (default: stdout)')
    args = parser.parse_args()
    groups = [[t.strip() for t in g.split(',') if t.strip()] for g in args.types]
    if any(not g for g in groups):
        parser.error('empty --types group')
    renames = []
    for r in args.rename:
        if '=' not in r or not r.split('=', 1)[0]:
            parser.error(f'--rename {r}: expected OLD=NEW')
        renames.append(tuple(r.split('=', 1)))
    if not groups and not renames:
        parser.error('nothing to normalise: give --types or --rename')
    norm, pattern = normaliser(groups)
    rename = renamer(renames)
    review = [re.compile(r) for r in args.review]
    logger = (lambda text: LOGGER_RE.sub('NLog.ILogger @log', text)) if args.any_logger else (lambda text: text)

    def index(entries, renamed):
        keyed = {}
        for key, body in entries:
            new_key = rename(key) if renamed else key
            lines = [logger(norm(rename(line) if renamed else line)) for line in body]
            keyed.setdefault(norm(new_key), []).append((key, lines, new_key != key))
        return keyed

    base_entries = read_dump(args.base)
    base, new = index(base_entries, True), index(read_dump(args.new), False)
    # The original headers of renamed base entries: in new, the forwarders left behind.
    forwarder_keys = {norm(key) for key, _ in base_entries if rename(key) != key}
    identical, moved, differ, shared, only_base, only_new = 0, [], [], [], [], []
    forwarders, reviewed, meta = [], [], []
    for key in sorted(set(base) | set(new)):
        b, n = base.get(key, []), new.get(key, [])
        if not b:
            if key in forwarder_keys and len(n) == 1:
                forwarders.append((key, n[0][1]))
            elif any(r.search(key) for r in review):
                reviewed.append((key, [], [line for entry in n for line in entry[1]]))
            else:
                only_new.append(key)
        elif not n:
            only_base.append(key)
        elif len(b) == 1 and len(n) == 1:
            (bkey, bbody, by_rename), (nkey, nbody, _) = b[0], n[0]
            if by_rename:
                bmeta = [line for line in bbody if line.strip().startswith(META)]
                nmeta = [line for line in nbody if line.strip().startswith(META)]
                if bmeta != nmeta:
                    meta.append((key, bmeta, nmeta))
                bbody = [line for line in bbody if not line.strip().startswith(META)]
                nbody = [line for line in nbody if not line.strip().startswith(META)]
            if bbody != nbody:
                if any(r.search(key) for r in review):
                    reviewed.append((key, bbody, nbody))
                else:
                    differ.append((key, bbody, nbody))
            else:
                identical += 1
                if bkey != nkey or by_rename:
                    moved.append((bkey, nkey))
        else:
            shared.append((key, [(k, lines) for k, lines, _ in b], [(k, lines) for k, lines, _ in n]))

    out = ['# il_moves report', '', f'- base: `{args.base}`', f'- new: `{args.new}`']
    for i, group in enumerate(groups, 1):
        out.append(f'- `@G{i}` = ' + ', '.join(f'`{t}`' for t in group))
    for old, new_text in renames:
        out.append(f'- rename `{old}` -> `{new_text}`')
    ok = not differ and not only_base and not only_new
    out += ['', f'- result: **{"SAME modulo the moves" if ok else "DIFFERENT"}**', '', '| | count |', '|---|---:|',
            f'| entries identical after normalisation | {identical} |',
            f'| of them moved to another type | {len(moved)} |',
            f'| paired entries that differ | {len(differ)} |',
            f'| keys several entries share (review below) | {len(shared)} |',
            f'| keys only in base | {len(only_base)} |', f'| keys only in new | {len(only_new)} |',
            f'| forwarders left behind (only in new, listed) | {len(forwarders)} |',
            f'| entries for review (--review, listed) | {len(reviewed)} |',
            f'| renamed entries whose flags / params / attributes changed (listed) | {len(meta)} |', '']
    if differ:
        out.append(f'## Paired entries that differ ({len(differ)})\n')
        for key, bbody, nbody in differ:
            out += [f'### `{key}`', '', '```diff']
            out += [l for l in difflib.unified_diff(bbody, nbody, 'base', 'new', lineterm='', n=3)][2:]
            out += ['```', '']
    for title, keys in (('Keys only in base', only_base), ('Keys only in new', only_new)):
        if keys:
            out.append(f'## {title} ({len(keys)})\n')
            out += [f'- `{k}`' for k in keys] + ['']
    if forwarders:
        out.append(f'## Forwarders left behind ({len(forwarders)})\n')
        for key, body in forwarders:
            out += [f'### `{key}`', '', '```'] + body + ['```', '']
    if meta:
        out.append(f'## Renamed entries: flags, parameters and attributes ({len(meta)})\n')
        for key, bmeta, nmeta in meta:
            out += [f'### `{key}`', '', '```diff'] + [f'-{line}' for line in bmeta] + [f'+{line}' for line in nmeta] + ['```', '']
    if reviewed:
        out.append(f'## For review ({len(reviewed)})\n')
        for key, bbody, nbody in reviewed:
            out += [f'### `{key}`', '', '```diff']
            out += [line for line in difflib.unified_diff(bbody, nbody, 'base', 'new', lineterm='', n=3)][2:]
            out += ['```', '']
    out.append(f'## Moved entries ({len(moved)}): old type -> new type\n')
    out += ['| entry | from | to |', '|---|---|---|']
    for bkey, nkey in moved:
        member = bkey.split('::', 1)[1] if '::' in bkey else bkey
        out.append(f'| `{member}` | `{bkey.split("::", 1)[0]}` | `{nkey.split("::", 1)[0]}` |')
    out.append('')
    out.append(f'## Keys several entries share ({len(shared)}): both sides, for review\n')
    for key, b, n in shared:
        out += [f'### `{key}`', '']
        for side, entries in (('base', b), ('new', n)):
            for raw, body in entries:
                out += [f'{side}: `{raw}`', '', '```'] + body + ['```', '']
    text = '\n'.join(out) + '\n'
    if args.report:
        with open(args.report, 'w', encoding='utf-8', newline='\n') as f:
            f.write(text)
        print(f'il_moves: {"SAME" if ok else "DIFFERENT"}: {identical} identical ({len(moved)} moved), {len(differ)} differ, '
              f'{len(shared)} shared keys, {len(only_base)}/{len(only_new)} only in base/new, {len(forwarders)} forwarders, '
              f'{len(reviewed)} for review; report: {args.report}')
    else:
        sys.stdout.write(text)
    return 0 if ok else 1


if __name__ == '__main__':
    sys.exit(main())

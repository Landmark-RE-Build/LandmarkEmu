#!/usr/bin/env python3
"""il_hop.py: compares two IlCompare dumps of the world server "modulo the Session hop" (rewrite steps P3a-P3f,
docs/refactor-plan.md "The Player entity").

When a WorldSession member moves into the Player, its body stays the same but reaches the session's remaining state
through one more step (`this` -> `this.Session`, or the implicit WorldSession conversion of a Player), and the
session's code that has not moved yet reaches the moved state through `this.Player`. IlCompare reports every such
method as changed. This script normalises both dumps so that exactly those differences vanish, and lists everything
else:

* the two type names (WorldSession, Player) become one (`@P`), so a body that moved from one to the other has the
  same key on both sides;
* the hop instructions are dropped: `call(virt) @P::get_Session()`, `call(virt) @P::get_Player()` and the implicit
  conversions `call @P::op_Implicit(@P)`; branch targets and exception regions are re-counted around them;
* `call` / `callvirt` of a `@P` member are the same (a call on `this` is `call`, one on `Session` / `Player` is
  `callvirt`);
* the property / field pairs named with --alias (e.g. `Character=currentCharacter`: the Player's property over the
  moved field) read and write as the field;
* the method flags (access) are left out of the comparison and listed separately: a moved field or method that the
  session still needs for a few steps is internal there.

Each base method is matched with the new method of the same normalised key; when both types have one (the moved body
and its forwarder), the one that matches is taken and the other is listed as the forwarder. Output: a Markdown report
with the counts, every method that still differs (with a diff), the forwarders, the methods only on one side and the
flag changes. Exit code 0 when no method body differs, 1 otherwise, 2 on bad arguments.

Usage (the dumps from `buildq.sh tool IlCompare <WorldServer.dll> --dump --report <file>`):
    python tools/refactor/il_hop.py <base-dump> <new-dump> [--alias Prop=field ...] [--report out.md]
"""

import argparse
import difflib
import re
import sys

SESSION = 'LandmarkEmulator.WorldServer.Network.WorldSession'
PLAYER = 'LandmarkEmulator.WorldServer.Game.Entities.Player'
TYPE_RE = re.compile(r'(?:' + re.escape(SESSION) + '|' + re.escape(PLAYER) + r')(?![\w.])')
INSTR_RE = re.compile(r'^    IL_(\d+): (\S+)(?: (.*))?$')
BRANCH_RE = re.compile(r'-> ([+-]\d+)')
REGION_RE = re.compile(r'IL_(\d+)')
HOP_RE = re.compile(r'^(?:call|callvirt) (?:instance )?@P @P::(?:get_Session|get_Player|op_Implicit)\((?:@P)?\)$')


def read_dump(path):
    """The dump's entries: header text without the assembly prefix -> list of body lines."""
    entries, current = {}, None
    with open(path, encoding='utf-8') as f:
        for line in f:
            line = line.rstrip('\n')
            if line.startswith('['):
                key = line.split('] ', 1)[1] if '] ' in line else line
                current = entries.setdefault(key, [])
                if current:   # same key twice (should not happen in one dump): keep them apart
                    current = entries.setdefault(key + ' #2', [])
            elif current is not None:
                current.append(line)
    return entries


def normalise(lines, aliases):
    """(flags, normalised body lines) of one entry."""
    flags, out, instrs, others = [], [], [], []
    for line in lines:
        line = TYPE_RE.sub('@P', line)
        m = INSTR_RE.match(line)
        if m:
            index, op, operand = int(m.group(1)), m.group(2), m.group(3) or ''
            instrs.append([index, op, operand])
        elif line.strip().startswith('flags:'):
            flags.append(line.strip())
        else:
            others.append((len(instrs), line))
    # Absolute branch targets first (the dump's '-> +N' counts from the branch itself), so dropping instructions can
    # re-count them.
    for ins in instrs:
        ins.append([ins[0] + int(b) for b in BRANCH_RE.findall(ins[2])] if ins[1].startswith(('b', 'leave', 'switch')) else [])
    keep, new_index = [], {}
    for ins in instrs:
        if ins[1] in ('call', 'callvirt') and HOP_RE.match(f'{ins[1]} {ins[2]}'):
            continue
        new_index[ins[0]] = len(keep)
        keep.append(ins)
    # A target that was a dropped hop instruction lands on the next kept one.
    def remap(old):
        while old not in new_index and old <= (instrs[-1][0] if instrs else 0):
            old += 1
        return new_index.get(old, len(keep))
    body = []
    for i, (index, op, operand, targets) in enumerate(keep):
        if targets:
            parts = iter(targets)
            operand = BRANCH_RE.sub(lambda _: f'-> {remap(next(parts)) - i:+d}', operand)
        if op in ('call', 'callvirt') and '@P' in operand:
            op = 'call*'
            for prop, field in aliases.items():
                g = re.match(r'^instance (.+) @P::get_' + re.escape(prop) + r'\(\)$', operand)
                s = re.match(r'^instance void @P::set_' + re.escape(prop) + r'\((.+)\)$', operand)
                if g:
                    op, operand = 'ldfld', f'{g.group(1)} @P::{field}'
                elif s:
                    op, operand = 'stfld', f'{s.group(1)} @P::{field}'
        body.append(f'    IL_{i:04d}: {op} {operand}'.rstrip())
    # The other lines (signature metadata, maxstack, locals before the instructions; exception regions after them)
    # stay where they were, with the region indexes re-counted.
    head = [l for at, l in others if at == 0]
    tail = [l for at, l in others if at > 0]
    tail = [REGION_RE.sub(lambda r: f'IL_{remap(int(r.group(1))):04d}', l) if l.strip().startswith('try ') else l for l in tail]
    return flags, head + body + tail


FORWARDER_RE = re.compile(r'^(?:ldarg(?:\.\d|\.s \d+)?|nop|ret|(?:call|callvirt) .*(?:' + re.escape(SESSION) + '|' + re.escape(PLAYER) + r')::.*)$')


def is_forwarder(lines):
    """A one-line forwarder: loads its arguments, calls one member of the other type (after the hop) and returns."""
    ops = [m.group(2) + (' ' + m.group(3) if m.group(3) else '') for m in map(INSTR_RE.match, lines) if m]
    calls = [o for o in ops if o.startswith(('call', 'callvirt')) and not HOP_RE.match(TYPE_RE.sub('@P', o))]
    return len(calls) == 1 and all(FORWARDER_RE.match(o) for o in ops)


def owner(key):
    return 'Player' if key.startswith(PLAYER) else 'WorldSession' if key.startswith(SESSION) else None


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('base')
    ap.add_argument('new')
    ap.add_argument('--alias', action='append', default=[], help='Prop=field: the property reads / writes as the field')
    ap.add_argument('--report')
    args = ap.parse_args()
    aliases = {}
    for a in args.alias:
        if '=' not in a:
            print(f'bad --alias {a}', file=sys.stderr)
            return 2
        p, f = a.split('=', 1)
        aliases[p.strip()] = f.strip()

    base, new = read_dump(args.base), read_dump(args.new)
    concerned = lambda key: owner(key) is not None
    # Only the two types (and their nested types) differ by the hop; every other entry must be byte-identical.
    by_norm_new = {}
    for key, lines in new.items():
        by_norm_new.setdefault(TYPE_RE.sub('@P', key), []).append(key)

    identical, moved, differ, forwarders, only_base, flag_changes, other_changed = [], [], [], [], [], [], []
    shapes = []   # the two types' (and their nested types') shape / member-order entries: listed for a reader
    unpaired = []   # a second new entry of a matched key that is no forwarder: a new body, listed for a reader
    used_new = set()
    base_keys_by_norm = {}
    for key in base:
        base_keys_by_norm.setdefault(TYPE_RE.sub('@P', key), []).append(key)
    for key, lines in base.items():
        nkey = TYPE_RE.sub('@P', key)
        candidates = by_norm_new.get(nkey, [])
        if not candidates:
            only_base.append(key)
            continue
        if not concerned(key) and key in new:
            used_new.add(key)
            if new[key] != lines:
                other_changed.append(key)
            else:
                identical.append(key)
            continue
        if key.endswith(('::<type>', '::<order>')):
            used_new.update(candidates)
            if any(normalise(new[c], aliases) == normalise(lines, aliases) for c in candidates):
                identical.append(key)
            else:
                shapes.append((key, candidates))
            continue
        bflags, bbody = normalise(lines, aliases)
        best, best_diff = None, None
        # The same key first (a member that stayed where it was), then the other type's.
        for cand in sorted(candidates, key=lambda c: c != key):
            cflags, cbody = normalise(new[cand], aliases)
            if cbody == bbody:
                best, best_diff = cand, None
                if cflags != bflags:
                    flag_changes.append((key, cand, bflags, cflags))
                break
            d = list(difflib.unified_diff(bbody, cbody, 'base ' + key, 'new ' + cand, lineterm='', n=2))
            if best_diff is None or len(d) < len(best_diff):
                best, best_diff = cand, d
        used_new.add(best)
        if best_diff is not None:
            differ.append((key, best, best_diff))
        elif owner(best) != owner(key):
            moved.append((key, best))
        else:
            identical.append(key)
    # A new entry no base entry was paired with, but whose key a base entry has: the other half of a moved member
    # (its forwarder), or a new body under a key that already existed (e.g. a type's first static initialiser).
    for nkey, cands in by_norm_new.items():
        for cand in cands:
            if cand not in used_new and any(TYPE_RE.sub('@P', k) == nkey for k in base_keys_by_norm.get(nkey, [])):
                used_new.add(cand)
                (forwarders if is_forwarder(new[cand]) else unpaired).append(cand)
    only_new = [k for k in new if k not in used_new]

    out = []
    out.append('# il_hop: IL compare modulo the Session hop\n')
    out.append(f'- base: `{args.base}`\n- new: `{args.new}`\n- aliases: {", ".join(f"{p}={f}" for p, f in aliases.items()) or "none"}\n')
    out.append(f'| | count |\n|---|---|\n| identical | {len(identical)} |\n| moved (WorldSession <-> Player, same body) | {len(moved)} |\n'
               f'| **differ** | {len(differ)} |\n| other types changed | {len(other_changed)} |\n| forwarders (second entry of a moved key) | {len(forwarders)} |\n'
               f'| only in base | {len(only_base)} |\n| only in new | {len(only_new)} |\n| flag changes | {len(flag_changes)} |\n'
               f'| type shapes changed (fields, properties, order: check by hand) | {len(shapes)} |\n'
               f'| new bodies sharing a key with a matched one (no forwarder: check by hand) | {len(unpaired)} |\n')
    if differ:
        out.append('\n## Differ\n')
        for key, cand, d in differ:
            out.append(f'\n### `{key}` vs `{cand}`\n\n```diff\n' + '\n'.join(d[:200]) + ('\n...' if len(d) > 200 else '') + '\n```\n')
    if other_changed:
        out.append('\n## Other entries changed (not WorldSession / Player)\n\n' + '\n'.join(f'- `{k}`' for k in other_changed) + '\n')
    if shapes:
        out.append('\n## Type shapes changed\n')
        for key, cands in shapes:
            b = normalise(base[key], aliases)[1]
            for c in cands:
                d = list(difflib.unified_diff(b, normalise(new[c], aliases)[1], 'base ' + key, 'new ' + c, lineterm='', n=0))
                out.append(f'\n### `{key}` vs `{c}`\n\n```diff\n' + '\n'.join(d) + '\n```\n')
    out.append('\n## Moved (same body after normalisation)\n\n' + '\n'.join(f'- `{a}` -> `{owner(b)}`' for a, b in moved) + '\n')
    out.append('\n## New bodies sharing a key with a matched one (no forwarder: check by hand)\n\n'
               + '\n'.join(f'- `{k}`' for k in unpaired) + '\n')
    out.append('\n## Forwarders\n\n' + '\n'.join(f'- `{k}`' for k in forwarders) + '\n')
    out.append('\n## Only in base\n\n' + '\n'.join(f'- `{k}`' for k in only_base) + '\n')
    out.append('\n## Only in new\n\n' + '\n'.join(f'- `{k}`' for k in only_new) + '\n')
    out.append('\n## Flag changes\n\n' + '\n'.join(f'- `{a}` -> `{b}`: {"; ".join(x)} -> {"; ".join(y)}' for a, b, x, y in flag_changes) + '\n')
    text = ''.join(out)
    if args.report:
        with open(args.report, 'w', encoding='utf-8', newline='\n') as f:
            f.write(text)
        print(f'il_hop: {len(identical)} identical, {len(moved)} moved, {len(differ)} differ, {len(other_changed)} other changed, '
              f'{len(forwarders)} forwarders, {len(only_base)} only in base, {len(only_new)} only in new, {len(flag_changes)} flag changes, '
              f'{len(shapes)} type shapes changed, {len(unpaired)} new bodies sharing a key')
    else:
        print(text)
    return 1 if differ or other_changed else 0


if __name__ == '__main__':
    sys.exit(main())

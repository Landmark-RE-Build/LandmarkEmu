#!/usr/bin/env python3
"""
Splits the dev commands' one big switch (LandmarkEmulator.WorldServer/Game/Operations/DevCommands.cs, inside Run) into
one partial file per command group: DevCommands.<Group>.cs, each holding

    private static Outcome Run<Group>(string raw, string line, string[] parts, List<WorldSession> everyone,
        List<WorldSession> targets, Source commandSource, List<string> replies)

with its own switch over parts[0] and `default: return Outcome.NotMine;`. The groups are the wiki's command pages
(tools/wiki_reference.py GROUPS, a command's group from DEV_GROUP; a command it does not name goes to Debug, as the
wiki lists it). Run keeps the line parsing, @Name, the usage check, the client-code targets and the try / catch, and
calls the groups in GROUPS order (RunGroups), then the old default reply. docs/refactor-plan.md, "Partial files and the
size guard"; tools/refactor/README.md.

What the move does to a case, and nothing else:
  - every line of a case section moves 8 columns left (the group switch sits two blocks less deep);
  - a `continue;` of the case itself (not inside a loop of the case: Run's foreach over the lines) becomes
    `return Outcome.SkipLine;` (Run then skips the "Dev command run" line, as `continue` did);
  - the parameters keep the names of Run's locals, so no case body is renamed.
Case sections keep their source order inside a group; comments stay with their case. A case that used a local
declared by an earlier case of the old switch (switch sections share one scope) no longer compiles; such a local is
declared in its own case by hand after the run (the script prints nothing for those: the compiler finds them).

Usage (from the repository root):
    python tools/refactor/split_devcommands.py --check     # the plan: groups, sections, continue lines; writes nothing
    python tools/refactor/split_devcommands.py --apply     # writes DevCommands.<Group>.cs and the new DevCommands.cs

Refuses (exit 1, nothing written) when a group file already exists, a section's labels belong to different groups,
the switch is not found where expected, or a line of a case is indented less than the case labels. Once the split is
done (no switch left, every group file there, Run calling RunGroups), --check prints "nothing to do" and exits 0, and
--apply refuses.
"""

import os
import re
import sys
import textwrap

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FOLDER = os.path.join(ROOT, 'LandmarkEmulator.WorldServer', 'Game', 'Operations')
MAIN = os.path.join(FOLDER, 'DevCommands.cs')

sys.path.insert(0, os.path.join(ROOT, 'tools'))
import wiki_reference  # noqa: E402  (GROUPS, DEV_GROUP)

LABEL = re.compile(r'^ {24}case "([^"]+)":\s*$')
SWITCH = ' ' * 20 + 'switch (parts[0])'
DEFAULT = ' ' * 24 + 'default:'
DEDENT = 8
# A group method's parameter list, on two lines: Run's locals, by their names in Run.
PARAMS = 'string raw, string line, string[] parts, List<WorldSession> everyone,'
PARAMS2 = '            List<WorldSession> targets, Source commandSource, List<string> replies)'
ARGS = 'raw, line, parts, everyone, targets, commandSource, replies'

HEADERS = {
    'Character': 'The player\'s own state: health, death and revival, resource pools and stats, goals, titles and unlocks, '
                 'first-time events, animations and emote timing, movement and safe-eject switches, worn tints, grief, '
                 'buffs, the position.',
    'Items': 'Items: giving and taking, overflow, coins, item and definition lookups, equipping, loot bags, item uses, '
             'wear and auto-resupply, the Spire resupply and Founder\'s items, vaults, chests, crafting and stations.',
    'Travel': 'Moving players: teleports, to another player or the own build site, falls, the Spire, caves and cavern '
              'trips, outposts, landscapes, portal crystals, graveyards and the nearest tree or treasure chest.',
    'Building': 'Build sites, props and designs: claiming, site names, music, permissions and expiry, the Pioneer start '
                'and slab, prop placement, editing, text, settings, costs and removal, the prop stream range, copy / '
                'paste, undo / redo, design placement, export and offers, fireworks.',
    'Terrain': 'The voxel terrain: carving and digging, materials, cells and their layers, terrain memory, regeneration, '
               'coarse copies, ore veins, own-voxel walls and blocks, cavern floor checks, outpost landscapes and '
               'rotation.',
    'World': 'The world itself: the world clock, tree pools, felling and streaming, outpost crystals and chests, the '
             'event island expiry, Barren recipes, loot pinatas and effects on the ground.',
    'Social': 'Social systems: system mail, the player\'s guild id, site rating votes.',
    'Commerce': 'Player Studio and the store: reviews, purchases, listing fees, store spend, the follow digest, the '
                'Showcase token, vendors, contests and portrait checks.',
    'Combat': 'Combat and creatures: the held weapon\'s attacks, projectiles, hits on and by creatures, spawning and '
              'clearing creatures, world NPC helpers, attack and caster info, combat statuses and states, the combat '
              'test switches, creature pathing and sight, creature weapons.',
    'Games': 'Site games and story tools: describing, joining, editing, starting and ending games, spawn teleports, the '
             'Game Finder, scores, control points, story props, links, factions, weapons, clicks, creature text and '
             'Play Mode.',
    'Server': 'Running the server: the shutdown countdown, broadcasts, kicks, the login and travel queue limits, the '
              'Teleport to Friend cooldown, garbage collection.',
    'Debug': 'Protocol and research probes: raw packets, test terrain cells and block data, dig modes, client Lua, '
             'system messages and UI events, log dumps of internal state, cave air and vein checks, test switches, '
             'guild and mail requests as if the client sent them, item slot lists; also the commands no wiki group '
             'names (loot / content reload), which the wiki lists under Debug.',
}


def fail(message):
    print('refused: ' + message)
    sys.exit(1)


def indent_of(s):
    return len(s) - len(s.lstrip(' '))


def wrap_comment(text):
    return ['// ' + l if l else '//' for l in textwrap.wrap(text, width=117)]


def case_level_continues(section):
    """Indexes of `continue;` lines of the case itself: no loop header encloses them inside the section."""
    found = []
    for i, s in enumerate(section):
        if s.strip() != 'continue;':
            continue
        level = indent_of(s)
        in_loop = False
        for j in range(i - 1, -1, -1):
            t = section[j]
            stripped = t.strip()
            if not stripped or stripped.startswith('//') or stripped in ('{', '}'):
                continue
            if indent_of(t) < level:
                level = indent_of(t)
                if re.match(r'(foreach|for|while)\s*\(|do\b', stripped):
                    in_loop = True
                    break
        if not in_loop:
            found.append(i)
    return found


def main():
    apply = '--apply' in sys.argv
    if not apply and '--check' not in sys.argv:
        print(__doc__)
        sys.exit(2)
    raw = open(MAIN, 'rb').read()
    bom = raw.startswith(b'\xef\xbb\xbf')
    text = raw.decode('utf-8-sig')
    newline = '\r\n' if '\r\n' in text else '\n'
    lines = text.split(newline)

    if SWITCH not in lines and 'RunGroups(' in text and all(
            os.path.exists(os.path.join(FOLDER, f'DevCommands.{g}.cs')) for g in wiki_reference.GROUPS):
        # The one-shot split is done (rewrite step S4): a check of the finished tree has nothing to do.
        if not apply:
            print(f'nothing to do: DevCommands.cs is already split into its {len(wiki_reference.GROUPS)} group files')
            return
        fail('DevCommands.cs is already split into its group files')
    try:
        start = lines.index(SWITCH)
    except ValueError:
        fail(f'"{SWITCH.strip()}" not found at 20 columns in DevCommands.cs')
    if lines[start + 1] != ' ' * 20 + '{':
        fail('the switch has no opening brace on the next line')
    try:
        default = lines.index(DEFAULT, start)
    except ValueError:
        fail('the switch has no default section at 24 columns')
    end = default + 1
    while lines[end] != ' ' * 20 + '}':
        end += 1
    default_body = lines[default + 1:end]
    if [s.strip() for s in default_body] != ['log.Warn($"Unknown dev command: {line}");', 'continue;']:
        fail('the default section is not the "Unknown dev command" reply')

    # Case sections: labels (one or more) followed by their body, up to the next label after a body.
    sections = []
    body = lines[start + 2:default]
    for s in body:
        if LABEL.match(s) and (not sections or not LABEL.match(sections[-1][-1])):
            sections.append([s])
        elif not sections:
            fail('code before the first case label: ' + s.strip())
        else:
            sections[-1].append(s)
    groups = {g: [] for g in wiki_reference.GROUPS}
    labels_seen = []
    continues = []
    for section in sections:
        labels = [LABEL.match(s).group(1) for s in section if LABEL.match(s)]
        labels_seen += labels
        kinds = {wiki_reference.DEV_GROUP.get(n, 'Debug') for n in labels}
        if len(kinds) != 1:
            fail(f'the labels {labels} belong to different groups: {sorted(kinds)}')
        for s in section:
            if s.strip() and indent_of(s) < 24:
                fail(f'a line of case {labels[0]} is indented less than the labels: {s.strip()}')
        moved = [s[DEDENT:] if s.strip() else s for s in section]
        for i in case_level_continues(moved):
            continues.append((labels[0], moved[i].strip()))
            moved[i] = moved[i][:indent_of(moved[i])] + 'return Outcome.SkipLine;'
        groups[kinds.pop()].append(moved)

    print(f'{len(sections)} case sections, {len(labels_seen)} labels.')
    for g, secs in groups.items():
        print(f'  {g}: {len(secs)} sections, {sum(len(s) for s in secs)} lines')
    for label, s in continues:
        print(f'  case {label}: "{s}" -> "return Outcome.SkipLine;"')
    for g in groups:
        if os.path.exists(os.path.join(FOLDER, f'DevCommands.{g}.cs')):
            fail(f'DevCommands.{g}.cs exists already')
    if not apply:
        return

    def write(path, out_lines):
        data = newline.join(out_lines).encode('utf-8')
        with open(path, 'wb') as f:
            f.write((b'\xef\xbb\xbf' if bom else b'') + data)

    for g, secs in groups.items():
        out = [f'// DevCommands.{g}.cs: part of the partial class DevCommands (main file: DevCommands.cs).', '//']
        out += wrap_comment(f'The dev commands of the {g} group (the wiki\'s {g} commands page, tools/wiki_reference.py). '
                            + HEADERS[g])
        out += ['',
                'namespace LandmarkEmulator.WorldServer.Game.Operations',
                '{',
                '    public static partial class DevCommands',
                '    {',
                '        /// <summary>',
                f'        /// Runs the line\'s command if it is one of the {g} group (<see cref="RunGroups"/>): each case runs it for',
                '        /// <paramref name="targets"/>. <see cref="Outcome.NotMine"/> when the command is not one of this group\'s.',
                '        /// </summary>',
                f'        private static Outcome Run{g}({PARAMS}',
                PARAMS2,
                '        {',
                '            switch (parts[0])',
                '            {']
        for s in secs:
            out += s
        out += ['                default:',
                '                    return Outcome.NotMine;',
                '            }',
                '            return Outcome.Ran;',
                '        }',
                '    }',
                '}',
                '']
        write(os.path.join(FOLDER, f'DevCommands.{g}.cs'), out)

    # The main file: the switch becomes the group call, then Outcome and RunGroups follow Run.
    call = [' ' * 20 + f'switch (RunGroups({ARGS}))',
            ' ' * 20 + '{',
            ' ' * 24 + 'case Outcome.NotMine:'] + default_body + [
            ' ' * 24 + 'case Outcome.SkipLine:',
            ' ' * 28 + 'continue;',
            ' ' * 20 + '}']
    new = lines[:start] + call + lines[end + 1:]
    # Run ends at the first line "        }" after the switch; the new members go right after it.
    run_end = next(i for i in range(start + len(call), len(new)) if new[i] == ' ' * 8 + '}')
    group_names = list(groups)
    chain = [' ' * 12 + f'Outcome outcome = Run{group_names[0]}({ARGS});']
    for g in group_names[1:]:
        chain += [' ' * 12 + 'if (outcome == Outcome.NotMine)', ' ' * 16 + f'outcome = Run{g}({ARGS});']
    members = ['',
               '        /// <summary>What a command group made of a command line (<see cref="RunGroups"/>).</summary>',
               '        private enum Outcome',
               '        {',
               '            /// <summary>The group ran the command; <see cref="Run"/> logs "Dev command run for ...".</summary>',
               '            Ran,',
               '            /// <summary>The command stopped early: nothing more is logged for the line (the switch\'s old',
               '            /// <c>continue</c>).</summary>',
               '            SkipLine,',
               '            /// <summary>The command is not one of the group\'s: the next group is asked.</summary>',
               '            NotMine,',
               '        }',
               '',
               '        /// <summary>',
               '        /// Runs a command line\'s command (<c>parts[0]</c>) in its group: the partial files DevCommands.&lt;Group&gt;.cs, one',
               '        /// per command page of the wiki (tools/wiki_reference.py), asked in a fixed order. Every command is a case of',
               '        /// exactly one group (LandmarkEmulator.Tests DevCommandUsageTests), so the order never decides which one runs.',
               '        /// <see cref="Outcome.NotMine"/> when no group has the command.',
               '        /// </summary>',
               f'        private static Outcome RunGroups({PARAMS}',
               PARAMS2,
               '        {'] + chain + [
               ' ' * 12 + 'return outcome;',
               '        }']
    new = new[:run_end + 1] + members + new[run_end + 1:]
    write(MAIN, new)
    print('written: DevCommands.cs and ' + ', '.join(f'DevCommands.{g}.cs' for g in groups))


if __name__ == '__main__':
    main()

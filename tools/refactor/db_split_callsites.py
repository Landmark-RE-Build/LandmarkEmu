#!/usr/bin/env python3
"""The world-server call-site rewrite of the database split (docs/refactor-plan.md, "Database split", step DB5).

World data moved from CharacterContext into LandmarkEmulator.Database.World (WorldContext / WorldDatabase), and the
world server reaches its three databases through one static facade, LandmarkEmulator.WorldServer/Database/Db.cs:
Db.Auth, Db.Characters, Db.World. This script rewrites the world server's call sites to it, so it can be run again
on code merged in later (a sync with client-0.695 brings the old forms back):

  DatabaseManager.Instance.CharacterDatabase.SaveWorldFields(   ->  Db.World.SaveFields(
  DatabaseManager.Instance.CharacterDatabase.SaveWorld(         ->  Db.World.Save(
  DatabaseManager.Instance.CharacterDatabase.NewWorldContext()  ->  Db.World.NewContext()
  DatabaseManager.Instance.CharacterDatabase.GetClaims() (and GetClaimPermissions, GetWorldProps, GetChestItems)
                                                                ->  Db.World.GetClaims() ...
  DatabaseManager.Instance.CharacterDatabase.SeparateWorld      ->  Db.World.SeparateWorld
  DatabaseManager.Instance.CharacterDatabase                    ->  Db.Characters
  (DatabaseManager also when written as [LandmarkEmulator.]Shared.Database.DatabaseManager)
  DatabaseManager.Instance.AuthDatabase                         ->  Db.Auth
  [LandmarkEmulator.]Database.Character.Model.<world model>     ->  [LandmarkEmulator.]Database.World.Model.<world model>
  Action<[LandmarkEmulator.]Database.Character.CharacterContext> on a world-data helper (WORLD_HELPERS below)
                                                                ->  Action<WorldContext>
  global using LandmarkEmulator.Database.Character.Legacy;      ->  global using LandmarkEmulator.Database.World.Model;
                                                                    (WorldServer and Tests GlobalUsings.cs)

Only LandmarkEmulator.WorldServer (and the two GlobalUsings.cs files) are touched: the other servers keep
DatabaseManager. Files keep their BOM, line endings and every other byte.

Afterwards it checks the world server for what it cannot rewrite safely and must be done by hand (exit 1, listing
them): SaveWorld / NewWorldContext / SaveWorldFields / GetMaxItemGuid on any expression (a local variable holding the
character database, for example; item guids go through ItemGuidAllocator), and the temporary Character.Legacy
namespace.

  python tools/refactor/db_split_callsites.py --check    # report what would change; exit 1 if anything would
  python tools/refactor/db_split_callsites.py --apply    # rewrite, then run the leftover check
"""
import argparse
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
SCOPE = 'LandmarkEmulator.WorldServer'
GLOBAL_USINGS = ['LandmarkEmulator.WorldServer/GlobalUsings.cs', 'LandmarkEmulator.Tests/GlobalUsings.cs']
# The facade itself is built on DatabaseManager (Db.Auth => DatabaseManager.Instance.AuthDatabase): never rewritten.
EXCLUDE = {'LandmarkEmulator.WorldServer/Database/Db.cs'}

WORLD_MODELS = ['ClaimModel', 'ClaimPermissionModel', 'ClaimVendorItemModel', 'ChestItemModel', 'WorldPropModel',
                'WorldPropBindingModel', 'WorldPropSettingModel', 'WorldAreaModel', 'SiteTemplateInstanceModel']
WORLD_READS = ['GetClaims', 'GetClaimPermissions', 'GetWorldProps', 'GetChestItems']

# Helpers whose Action<CharacterContext> parameter carries a world-data change (file, the declaration's start).
WORLD_HELPERS = [
    ('LandmarkEmulator.WorldServer/Game/Games/StoryTools.Links.cs', 'private static void Save(Action<'),
]

# DatabaseManager written with its namespace (Shared.Database.DatabaseManager...) counts too.
MANAGER = r'(?:(?:global::)?(?:LandmarkEmulator\.)?Shared\.Database\.)?DatabaseManager\.Instance'
PREFIX = MANAGER + r'\.CharacterDatabase'
RULES = [
    (re.compile(PREFIX + r'\.SaveWorldFields\('), 'Db.World.SaveFields('),
    (re.compile(PREFIX + r'\.SaveWorld\('), 'Db.World.Save('),
    (re.compile(PREFIX + r'\.NewWorldContext\(\)'), 'Db.World.NewContext()'),
    (re.compile(PREFIX + r'\.(' + '|'.join(WORLD_READS) + r')\('), r'Db.World.\1('),
    (re.compile(PREFIX + r'\.SeparateWorld\b'), 'Db.World.SeparateWorld'),
    (re.compile(PREFIX + r'\b'), 'Db.Characters'),
    (re.compile(MANAGER + r'\.AuthDatabase\b'), 'Db.Auth'),
    (re.compile(r'\b((?:LandmarkEmulator\.)?Database)\.Character\.Model\.(' + '|'.join(WORLD_MODELS) + r')\b'),
     r'\1.World.Model.\2'),
]
CONTEXT_PARAM = re.compile(r'Action<(?:LandmarkEmulator\.)?Database\.Character\.CharacterContext>')
LEGACY_USING = 'global using LandmarkEmulator.Database.Character.Legacy;'
WORLD_USING = 'global using LandmarkEmulator.Database.World.Model;'

LEFTOVERS = [
    (re.compile(r'\.(SaveWorld|SaveWorldFields|NewWorldContext)\('), 'world data through the character database'),
    (re.compile(r'\.GetMaxItemGuid\('), 'item guid maximum: use ItemGuidAllocator.Start'),
    (re.compile(r'Database\.Character\.Legacy'), 'the temporary legacy world models'),
    (re.compile(r'\bCharacters\.SeparateWorld\b'), "SeparateWorld is the world database's (Db.World.SeparateWorld)"),
    (re.compile(r'Shared\.Database\.Db\.'), 'Db is LandmarkEmulator.WorldServer.Db, not in Shared.Database'),
]


def read(path):
    raw = open(path, 'rb').read()
    bom = raw.startswith(b'\xef\xbb\xbf')
    return raw[3:].decode('utf-8') if bom else raw.decode('utf-8'), bom


def write(path, text, bom):
    open(path, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + text.encode('utf-8'))


def sources():
    for folder, dirs, files in os.walk(os.path.join(ROOT, SCOPE)):
        dirs[:] = [d for d in dirs if d not in ('bin', 'obj')]
        for f in files:
            rel = os.path.relpath(os.path.join(folder, f), ROOT).replace(os.sep, '/')
            if f.endswith('.cs') and rel not in EXCLUDE:
                yield rel


def rewrite(rel, text):
    count = 0
    for pattern, replacement in RULES:
        text, n = pattern.subn(replacement, text)
        count += n
    for helper_file, start in WORLD_HELPERS:
        if rel == helper_file:
            lines = text.split('\n')
            for i, line in enumerate(lines):
                if start in line and CONTEXT_PARAM.search(line):
                    lines[i] = CONTEXT_PARAM.sub('Action<WorldContext>', line)
                    count += 1
            text = '\n'.join(lines)
    if rel in GLOBAL_USINGS and (LEGACY_USING in text or WORLD_USING not in text):
        text = re.sub(re.escape(LEGACY_USING) + r'\r?\n', '', text)
        if WORLD_USING not in text:
            # In sorted place: right after the world database's root namespace.
            anchor = re.search(r'global using LandmarkEmulator\.Database\.World;(\r?\n)', text)
            if anchor is None:
                raise SystemExit(f'{rel}: no "global using LandmarkEmulator.Database.World;" line to put {WORLD_USING} after')
            text = text[:anchor.end()] + WORLD_USING + anchor.group(1) + text[anchor.end():]
        count += 1
    return text, count


def leftovers():
    found = []
    for rel in sources():
        text, _ = read(os.path.join(ROOT, rel))
        for number, line in enumerate(text.split('\n'), 1):
            code = line.split('//')[0]
            for pattern, why in LEFTOVERS:
                if pattern.search(code):
                    found.append(f'{rel}:{number}: {why}: {line.strip()}')
    for rel in GLOBAL_USINGS:
        text, _ = read(os.path.join(ROOT, rel))
        if LEGACY_USING in text:
            found.append(f'{rel}: still imports the temporary legacy world models')
    return found


def main():
    parser = argparse.ArgumentParser(description=__doc__.split('\n')[0])
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument('--check', action='store_true', help='report only; exit 1 if anything would change')
    mode.add_argument('--apply', action='store_true', help='rewrite the call sites, then check for leftovers')
    args = parser.parse_args()

    changed, total = [], 0
    for rel in sorted(set(sources()) | set(GLOBAL_USINGS)):
        path = os.path.join(ROOT, rel)
        text, bom = read(path)
        new, count = rewrite(rel, text)
        if new != text:
            changed.append((rel, count))
            total += count
            if args.apply:
                write(path, new, bom)
    for rel, count in changed:
        print(f'{rel}: {count} site(s)')
    print(f'{"rewrote" if args.apply else "would rewrite"} {total} site(s) in {len(changed)} file(s)')
    if args.check:
        return 1 if changed else 0
    rest = leftovers()
    for line in rest:
        print('LEFT: ' + line)
    if rest:
        print(f'{len(rest)} site(s) need a hand edit (see above)')
        return 1
    return 0


if __name__ == '__main__':
    sys.exit(main())

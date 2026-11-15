#!/usr/bin/env python3
"""Writes the first lane ownership tables of the rework (rewrite step W0.8, docs/refactor-plan.md "The lanes").

Outputs (committed; after this step they are edited, not regenerated: see lane_check.py --record):
  tools/refactor/packet-owners.tsv   one row per zone (base, sub, direction): the owning lane and every product file
                                     that sends, reads or names it
  tools/refactor/lanes.tsv           one row per tracked file: the lane that owns it (product AND test files), plus the
                                     folder rules that say where a lane may add new files

How the owners are chosen (in this order):
  packets   1. the explicit overrides below (LANE_FAMILIES / SUB_OVERRIDES: the lane table of docs/refactor-plan.md);
            2. the evidence in the code: every product file that names the (base, sub) - the opcode enum value with that
               sub, a generated <Family>Sub constant, a message model of it and the files that use the model, a sub
               constant of a single-family file, a case label of a single-family sub switch, or a comment that names
               "<Family> [sub] 0xNN". Code counts 3, a comment 1; only game and service files vote (the handlers and
               models follow their system), the family's lane from step 1 gets a bonus of 2;
            3. the family's lane from step 1; 4. the family's own evidence (its base-level sites); 5. core (no lane converts it
               in Phase 4).
  files     the module rules of Tests/Architecture/Lanes.cs (rewrite step H7a) for the world server's game folders;
            handler files follow the family they handle; Protocol models follow their packet's owner; the other
            projects by the service a file implements; test code by the game classes it uses most; goldens by their
            family, module or command. Everything else is "core": no lane edits it.

  python tools/refactor/lane_owners.py           # write both tables
  python tools/refactor/lane_owners.py --check   # exit 1 when a table would change (before it is edited by hand)
  python tools/refactor/lane_owners.py --review  # also print the sub rows whose owner differs from the family's
"""
import collections
import os
import re
import subprocess
import sys

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT_PACKETS = 'tools/refactor/packet-owners.tsv'
OUT_LANES = 'tools/refactor/lanes.tsv'

LANES = ['L1a', 'L1b', 'L2', 'L3', 'L4', 'L5', 'L6', 'L7', 'L8', 'L9', 'L10', 'L11', 'L12', 'L13', 'TrackD', 'core']
WS = 'LandmarkEmulator.WorldServer/'

# ---------------------------------------------------------------------------------------------------------------
# The lane table of docs/refactor-plan.md ("The lanes"): the families each lane converts.
# ---------------------------------------------------------------------------------------------------------------
LANE_FAMILIES = {
    # L1a Social I
    'Groups': 'L1a', 'Friend': 'L1a', 'Ignore': 'L1a',
    # L1b Social II
    'Chat': 'L1b', 'Guild': 'L1b', 'Mail': 'L1b', 'Trade': 'L1b', 'Voice': 'L1b', 'Notifications': 'L1b',
    'TargetClientNotOnline': 'L1b', 'UpdateGuildTag': 'L1b',
    # L2 Sites
    'Claims': 'L2', 'ClaimReportSubmission': 'L2', 'BugSubmission': 'L2',
    # L3 Fixtures
    'Prop': 'L3', 'Chest': 'L3', 'LootPinata': 'L3', 'UpdatePropInteractionState': 'L3',
    # L4 Progression
    'Achievement': 'L4', 'FirstTimeEvent': 'L4', 'PlayerTitle': 'L4', 'ClientMembershipActivation': 'L4',
    # L5 Items and production
    'Inventory': 'L5', 'Recipe': 'L5', 'ActionManager': 'L5', 'KnownProp': 'L5',
    # L6 Games
    'InstancedGame': 'L6', 'GameScripting': 'L6', 'AreaDefinition': 'L6',
    # L7 Construction
    'VoxelConstruction': 'L7', 'Template': 'L7', 'Tool': 'L7', 'Palette': 'L7', 'MarketplaceImage': 'L7',
    'WorldEditing': 'L7', 'TerrainCell': 'L7',
    # L8 Economy
    'InGamePurchase': 'L8', 'ClientInGamePurchase': 'L8', 'ClaimVendor': 'L8', 'Rating': 'L8', 'Fotomat': 'L8',
    'CommerceSessionRequest': 'L8', 'CommerceSessionResponse': 'L8', 'PlayerStudioRegistered': 'L8',
    'AddClientPortraitCrc': 'L8',
    # L9 Combat
    'Ability': 'L9', 'Combat': 'L9', 'Target': 'L9', 'HeroicMovement': 'L9', 'Encounter': 'L9', 'Projectile': 'L9',
    'Grief': 'L9',
    # L10 Npc and characters (PlayerUpdate: its client-to-server subs; the other subs follow their system)
    'PlayerUpdate': 'L10', 'CharacterCustomization': 'L10', 'Inspect': 'L10', 'Resources': 'L10',
    'PreferencePacket': 'L10',
    # L11 World
    'Teleport': 'L11', 'WarpNetwork': 'L11', 'ZoneSafeTeleportRequest': 'L11', 'SendZoneDetails': 'L11',
    'LoginQueueStatus': 'L11',
    # L12 Operations and client: admin, broadcasts, the client UI, kicks, shutdown, MOTD, zone-in, client state,
    # telemetry
    'Admin': 'L12', 'Broadcast': 'L12', 'HudManager': 'L12', 'Ui': 'L12', 'ClientPcData': 'L12',
    'ProceduralDataMonitorUpdateRequest': 'L12', 'ProceduralDataMonitorUpdateResponse': 'L12',
    'ClientKickedFromServer': 'L12', 'ClientPendingKickFromServer': 'L12', 'WorldShutdownNotice': 'L12',
    'MOTD': 'L12', 'ShowSystemMessage': 'L12', 'ClientIsReady': 'L12', 'ClientFinishedLoading': 'L12',
    'ClientBeginZoning': 'L12', 'GameTimeSync': 'L12', 'KeepAlive': 'L12', 'ClientLog': 'L12',
    'ClientMetrics': 'L12', 'ClientLuaMetrics': 'L12', 'ClientLogout': 'L12', 'ZoneDoneSendingInitialData': 'L12',
    'CharacterSelectSessionRequest': 'L12', 'CharacterSelectSessionResponse': 'L12', 'SetLocale': 'L12',
    # L13 Command 0x1E (Phase 5, serial)
    'Command': 'L13',
    # The core chain's own packets (SendSelf; the login burst and movement frames are Phase 5 steps W3.2 / W3.3)
    'SendSelfToClient': 'core', 'PlayerUpdatePosition': 'core', 'InitializationParameters': 'core',
    'ClientGameSettings': 'core', 'ReferenceData': 'core',
}

# Subs of a family that another lane owns (the lane table names them; the rest of the family keeps the family's lane).
SUB_OVERRIDES = {
    ('Command', 0x13): 'L1a',                             # ConfirmFriendRequest (L1a sends it)
    # ConfirmFriendResponse 0x14 stays the Command lane's (L13): its handler is a case of the Command switch, which
    # cannot move to an L1a file unchanged (pre-Phase-4 fixups).
    ('Command', 0x20): 'L1a',                             # IgnoreRequest (the W0.7 pilot; L1a converts the rest)
}

# Families a lane never takes by evidence alone (Command: every sub is L13's but the ones above;
# the lanes keep the old entry points the Command handler calls until L13 converts them).
FAMILY_FIXED = {'Command'}

# ---------------------------------------------------------------------------------------------------------------
# File rules
# ---------------------------------------------------------------------------------------------------------------
# The world server's game folders (Tests/Architecture/Lanes.cs, step H7a): (folder, stems or None, lane); the more
# specific rule (a stem rule of a folder) wins over the folder's own rule.
GAME_RULES = [
    ('Game/Social', ['Groups', 'RemoteGroups', 'IGroupService', 'Friends', 'FriendPositions', 'Ignores'], 'L1a'),
    ('Game/Social', None, 'L1b'),
    ('Game/WorldChannel', ['ICommerceService', 'LocalCommerceService', 'RemoteCommerceService'], 'L8'),
    ('Game/WorldChannel', None, 'L1b'),
    ('Game/Sites', None, 'L2'),
    ('Game/Operations', ['Reports'], 'L2'),
    ('Game/Fixtures', None, 'L3'),
    ('Game/Npc', ['LootPinatas'], 'L3'),
    ('Game/Progression', None, 'L4'),
    ('Game/Items', None, 'L5'),
    ('Game/Production', None, 'L5'),
    ('Game/Inventory', None, 'L5'),
    ('Game/Games', None, 'L6'),
    ('Game/Construction', None, 'L7'),
    ('Game/Terrain', None, 'L7'),
    ('Game/Economy', ['Gallery'], 'TrackD'),
    ('Game/Economy', None, 'L8'),
    ('Game/Characters', ['Portraits'], 'L8'),
    ('Game/Combat', None, 'L9'),
    ('Game/Npc', None, 'L10'),
    ('Game/Characters', None, 'L10'),
    ('Game/Sessions', ['Afk'], 'L10'),
    ('Game/World', None, 'L11'),
    ('Game/Operations', None, 'L12'),
    ('Game/ClientUi', None, 'L12'),
    ('Game/Sessions', None, 'L12'),
    ('Game/Content', None, 'TrackD'),
    ('Game/Entities', None, 'core'),   # the Player and the session: the core chain's, never a lane's
    ('Game', None, 'core'),            # the shared helpers at the Game/ root
]

# The flat handler files (Network/Handlers/*.cs): their lane is pinned by Tests/Architecture/handler-locations.txt.
FLAT_HANDLERS = {
    'ActionBarHandler': 'L5', 'CraftingHandler': 'L5', 'InventoryHandler': 'L5', 'ActivityHandler': 'L4',
    'AreaDefinitionHandler': 'L6', 'CharacterSelectHandler': 'L12', 'ChatHandler': 'L1b', 'VoiceHandler': 'L1b',
    'ClaimsHandler': 'L2', 'CombatHandler': 'L9', 'PropHandler': 'L3', 'TerrainHandler': 'L7',
}

# Files of the other projects that a lane owns (everything else in those projects is core).
SERVICE_FILES = {
    'LandmarkEmulator.SocialServer/ClientPackets.cs': 'L1a',   # Friend / Command ConfirmFriend builders
    'LandmarkEmulator.SocialServer/ClientPackets.Mail.cs': 'L1b',   # the Mail builder (pre-Phase-4 fixups)
    'LandmarkEmulator.SocialServer/FriendService.cs': 'L1a',
    'LandmarkEmulator.SocialServer/GroupService.cs': 'L1a',
    'LandmarkEmulator.SocialServer/IgnoreService.cs': 'L1a',
    'LandmarkEmulator.SocialServer/PresenceService.cs': 'L1a',
    'LandmarkEmulator.SocialServer/ChatService.cs': 'L1b',
    'LandmarkEmulator.SocialServer/MailService.cs': 'L1b',
    'LandmarkEmulator.SocialServer/MatchmakingService.cs': 'L6',
    'LandmarkEmulator.Shared/Game/GroupPackets.cs': 'L1a',     # deleted by L1a
    'LandmarkEmulator.WorldChannel/TradeBroker.cs': 'L1b',
    'LandmarkEmulator.WorldChannel/RatingBroker.cs': 'L8',
    'LandmarkEmulator.WorldChannel/VoteStore.cs': 'L8',
    'LandmarkEmulator.WorldChannel/EncounterBroker.cs': 'L9',
    'LandmarkEmulator.WorldChannel/Sinks.cs': 'L12',
    'LandmarkEmulator.WorldChannel/Logout.cs': 'L12',
    'LandmarkEmulator.CommerceServer/ClientPackets.cs': 'L8',
    'LandmarkEmulator.CommerceServer/CommerceStore.cs': 'L8',
    'LandmarkEmulator.CommerceServer/ContestService.cs': 'L8',
    'LandmarkEmulator.CommerceServer/FollowService.cs': 'L8',
    'LandmarkEmulator.CommerceServer/PortraitService.cs': 'L8',
    'LandmarkEmulator.CommerceServer/ProductService.cs': 'L8',
    'LandmarkEmulator.Definitions/Kinds/Fixtures/PropKinds.cs': 'L3',
    'LandmarkEmulator.Definitions/Kinds/Inventory/ItemKinds.cs': 'L5',
    'LandmarkEmulator.Definitions/Kinds/Progression/AchievementKinds.cs': 'L4',
    'data/WeaponAnimationClasses.txt': 'L9',
    # The service messages between the processes (a lane that converts a forwarded family edits its own messages)
    'LandmarkEmulator.Internal/Social/AdminFriends.cs': 'L1a',
    'LandmarkEmulator.Internal/Social/CharacterSelectFriends.cs': 'L1a',
    'LandmarkEmulator.Internal/Social/FriendAccept.cs': 'L1a',
    'LandmarkEmulator.Internal/Social/FriendRemoveRequest.cs': 'L1a',
    'LandmarkEmulator.Internal/Social/GroupMessages.cs': 'L1a',
    'LandmarkEmulator.Internal/Social/GuildInvites.cs': 'L1b',
    'LandmarkEmulator.Internal/Social/GuildKicks.cs': 'L1b',
    'LandmarkEmulator.Internal/Social/GuildRankChanges.cs': 'L1b',
    'LandmarkEmulator.Internal/Social/MailMessages.cs': 'L1b',
    'LandmarkEmulator.Internal/Social/MatchmakingMessages.cs': 'L6',
    'LandmarkEmulator.Internal/WorldChannel/EncounterMessages.cs': 'L9',
    'LandmarkEmulator.Internal/WorldChannel/RatingMessages.cs': 'L8',
    'LandmarkEmulator.Internal/WorldChannel/TradeMessages.cs': 'L1b',
}
SERVICE_PREFIXES = [
    ('LandmarkEmulator.SocialServer/GuildService', 'L1b'),
    ('LandmarkEmulator.Internal/Commerce/', 'L8'),
    ('data/definitions/achievements/', 'L4'), ('data/definitions/items/', 'L5'), ('data/definitions/props/', 'L3'),
    ('data/schemas/achievements.', 'L4'), ('data/schemas/items.', 'L5'), ('data/schemas/prop-', 'L3'),
    ('LandmarkEmulator.WorldServer/Resources/Content/', 'TrackD'),
    ('LandmarkEmulator.WorldServer/Resources/Npcs/', 'L10'),
]

# Protocol records shared by the families of one lane (the rest are core).
RECORD_FILES = {
    'Records/NameBlock.cs': 'L1a',
    'Records/Achievement.cs': 'L4', 'Records/Objective.cs': 'L4', 'Records/RewardBundle.cs': 'L4',
    'Records/Definitions/Achievements/': 'L4', 'Records/Definitions/Items/': 'L5', 'Records/Definitions/Props/': 'L3',
    'Records/InventoryItem.cs': 'L5', 'Records/Mount.cs': 'L10',
}

# Folders where lanes may add new files besides the folders they own files in ('*' = every lane).
ADD_RULES = [
    ('data/definitions/', '*'),                     # S6: a lane's new definition kinds (manifest.json stays core)
    ('data/schemas/', '*'),
    ('LandmarkEmulator.Definitions/Kinds/', '*'),
    ('LandmarkEmulator.Definitions/Seeding/', 'TrackD'),
    ('LandmarkEmulator.Database.World/Definitions/', 'TrackD'),
    ('LandmarkEmulator.Tests/Golden/Definitions/Tables/', '*'),
    ('LandmarkEmulator.Tests/Golden/Handlers/', '*'),        # the handler table of a family or a lane slice of one
    ('docs/packets/', '*'),
    ('notes/', '*'),                                # notes/<lane>.md (lane_check.py also checks the name)
]

# Test files whose owner an earlier step fixed.
TEST_OVERRIDES = {
    'LandmarkEmulator.Tests/Rules/ObserverLeadsRuleTests.cs': 'L1b',   # its IGuildCache fake is retyped with L1b
    # PacketLayoutTests, split by lane in the pre-Phase-4 fixups (each part holds the layouts of its lane's packets;
    # the main file, with the cross-family sub-width theory, is core).
    'LandmarkEmulator.Tests/Packets/PacketLayoutTests.cs': 'core',
}
TEST_OVERRIDES.update({'LandmarkEmulator.Tests/Packets/PacketLayoutTests.%s.cs' % lane: lane for lane in
                       ['L1a', 'L1b', 'L2', 'L3', 'L4', 'L5', 'L6', 'L7', 'L8', 'L9', 'L10', 'L11', 'L12', 'L13']})

# Test folders that are infrastructure (core) whatever their code uses.
TEST_CORE_DIRS = ['Architecture', 'Support', 'Framework', 'Harness', 'Config', 'Database', 'Data', 'Definitions',
                  'PatchPacks', 'ClientLaunch', 'Local', 'Ticks']
GOLDEN_CORE_DIRS = ['Player', 'Ticks', 'Database', 'Parser', 'Harness']

# Identifiers too generic to vote for a lane when a test file names them.
GENERIC_NAMES = {'Player', 'Health', 'Item', 'Items', 'Mount', 'Stat', 'Objective', 'Achievement', 'Target', 'Tool',
                 'Program', 'Config', 'Entry', 'Kind', 'Result', 'State', 'Info', 'Data', 'Record', 'Request',
                 'Reply', 'Message', 'Settings', 'Options', 'Rules', 'Sub', 'Side', 'Job', 'Store', 'Status', 'Task',
                 'Request', 'Packet', 'Entry', 'Names', 'Fixture', 'Session'}

# Test files of the core chain and the protocol core (core whatever their code uses), by name.
TEST_CORE_FILES = {
    'Handlers/HandlerTableGoldenTests.cs', 'Handlers/SubSweepGoldenTests.cs',
    'Packets/MessageManagerRegistrationTests.cs', 'Packets/ModelMappingGoldenTests.cs', 'Packets/ModelRoundTripTests.cs',
    'Packets/OpcodeCodecTests.cs', 'Packets/PacketIOTests.cs', 'Packets/PacketPrimitiveTests.cs',
    'Packets/ParserDecodingTests.cs', 'Packets/ParserGoldenTests.cs', 'Packets/ParserVerbTests.cs',
    'Packets/ZoneDispatcherTests.cs', 'Packets/ZonePreDispatchTests.cs', 'Packets/ZoneRegistryTests.cs',
    'Packets/ZoneSettingsTests.cs', 'Packets/LoginLayoutTests.cs', 'Packets/LoginModelTests.cs',
    'Packets/SendSelfCaptureTests.cs', 'Packets/SendSelfNamedRecordTests.cs', 'Packets/InternalMessageTests.cs',
    'Rules/PlayerFacadeTests.cs', 'Rules/PlayerTwinTests.cs', 'Rules/PlayerGoldenTests.cs',
    'Rules/PlayerLoginGoldenTests.cs', 'Rules/PlayerMovementGoldenTests.cs', 'Rules/PlayerSessionEndGoldenTests.cs',
    'Rules/EntityGuidTests.cs', 'Rules/WorldEntryTests.cs', 'Rules/GeometryRuleTests.cs',
    'Rules/WebApiCredentialsTests.cs', 'Rules/AccountRulesTests.cs', 'Rules/CultureTests.cs',
}


# ---------------------------------------------------------------------------------------------------------------
def git_files():
    out = subprocess.run(['git', '-C', REPO, 'ls-files', '-z'], check=True, capture_output=True).stdout
    return sorted(p for p in out.decode('utf-8').split('\0') if p)


def read(path):
    with open(os.path.join(REPO, path), encoding='utf-8-sig', errors='replace') as f:
        return f.read()


_TOKEN = re.compile(r"""//[^\n]*|/\*.*?\*/|\$*@\$*"(?:[^"]|"")*"|\$*\"\"\"[\s\S]*?\"\"\"|\$*"(?:\.|[^"\\n])*"|'(?:\.|[^'\\n])+'""", re.S)
_NOT_NL = re.compile(r'[^\n]')


def split_code(text):
    """(code, comments): the text with comments and literals blanked, and the comment text alone (line breaks kept)."""
    code, comments = [], []
    last = 0
    for m in _TOKEN.finditer(text):
        gap = text[last:m.start()]
        code.append(gap)
        comments.append(_NOT_NL.sub(' ', gap))
        tok = m.group(0)
        if tok.startswith('/'):
            code.append(_NOT_NL.sub(' ', tok))
            comments.append(tok)
        else:
            code.append(_NOT_NL.sub('_', tok))
            comments.append(_NOT_NL.sub(' ', tok))
        last = m.end()
    code.append(text[last:])
    comments.append(_NOT_NL.sub(' ', text[last:]))
    return ''.join(code), ''.join(comments)



def num(s):
    return int(s, 16) if s.lower().startswith('0x') else int(s)


# ---------------------------------------------------------------------------------------------------------------
# The protocol tables
# ---------------------------------------------------------------------------------------------------------------
def opcode_enum():
    """name -> (base, sub or None) of every ZoneMessageOpcode value (the codec's wire bytes)."""
    found = {}
    for m in re.finditer(r'^\s*(\w+)\s*=\s*(0x[0-9A-Fa-f]+)', read('LandmarkEmulator.Protocol/Zone/ZoneMessageOpcode.cs'),
                         re.M):
        value = int(m.group(2), 16)
        h = '%X' % value
        if len(h) % 2:
            h = '0' + h
        h = h.rjust(4, '0')
        b = []
        pos = 0
        while pos < len(h):
            byte = int(h[pos:pos + 2], 16)
            if not b and byte == 0 and len(h) - pos > 4:
                pos += 2
                continue
            b.append(byte)
            pos += 2
        base = b[0] | (b[1] << 8)
        rest = b[2:]
        if b[0] == 0x26 and b[1] == 0 and rest:
            sub = rest[0]
        elif rest:
            sub = sum(x << (8 * i) for i, x in enumerate(rest))
        else:
            sub = None
        found[m.group(1)] = (base, sub)
    return found


def zone_bases():
    text = read('LandmarkEmulator.Protocol/Zone/ZoneBase.cs')
    return {int(m.group(2), 16): m.group(1) for m in re.finditer(r'^\s*(\w+)\s*=\s*(0x[0-9A-Fa-f]+)', text, re.M)}


def sub_constants(files):
    """'<Family>Sub.<Name>' -> value, and family -> {value: name}."""
    consts, names = {}, collections.defaultdict(dict)
    # The generated classes, and a family's hand-written one beside its models (IgnoreSub: no id table lists it).
    for p in files:
        if p.startswith('LandmarkEmulator.Protocol/Zone/') and p.endswith('Sub.cs') and (
                p.startswith('LandmarkEmulator.Protocol/Zone/Subs/') or 'static class ' + os.path.basename(p)[:-3] in read(p)):
            cls = os.path.basename(p)[:-3]
            fam = cls[:-3]
            for m in re.finditer(r'const uint (\w+) = (0x[0-9A-Fa-f]+|\d+);', read(p)):
                consts[cls + '.' + m.group(1)] = num(m.group(2))
                names[fam].setdefault(num(m.group(2)), m.group(1))
    return consts, names


def client_rows():
    rows = []
    with open(os.path.join(REPO, 'LandmarkEmulator.Tests/Data/client-subs-695.tsv'), encoding='utf-8') as f:
        for line in f:
            line = line.rstrip('\r\n')
            if not line or line.startswith('#') or line.startswith('family\t'):
                continue
            c = line.split('\t')
            rows.append((int(c[0], 16), c[1], c[2], None if c[4] == '-' else int(c[4], 16), c[5], c[7] if len(c) > 7 else ''))
    return rows


# ---------------------------------------------------------------------------------------------------------------
def game_lane(path):
    rel = path[len(WS):]
    folder, _, name = rel.rpartition('/')
    stem = name.split('.')[0]
    # A lane's part of the Defs facade (Game/Content/Defs.<lane>.cs, pre-Phase-4 fixups): that lane's S6 kinds.
    m = re.fullmatch(r'Defs\.(\w+)\.cs', name)
    if folder == 'Game/Content' and m and m.group(1) in LANES:
        return m.group(1)
    for f, stems, lane in GAME_RULES:
        if f == folder and (stems is None or stem in stems):
            return lane
    return None


def product_lane(path):
    """The lane of a product file that does not depend on the packet owners (None: decided later)."""
    if path in SERVICE_FILES:
        return SERVICE_FILES[path]
    for prefix, lane in SERVICE_PREFIXES:
        if path.startswith(prefix):
            return lane
    if path.startswith(WS + 'Game/'):
        rel = path[len(WS):]
        if rel.count('/') >= 2 and game_lane(path) is None:
            raise SystemExit('no lane rule for ' + path)
        return game_lane(path) or 'core'
    return None


def is_core_named(path):
    """The files no lane may edit (docs/refactor-plan.md "The lanes"): the shared protocol tables, the build files, the
    session and the Player."""
    base = os.path.basename(path)
    if base in ('ZoneMessageOpcode.cs', 'ZoneFamilies.cs', 'ZoneBase.cs', 'GlobalUsings.cs') or path.endswith(
            ('.sln', '.csproj')):
        return True
    if path.startswith('LandmarkEmulator.Protocol/Zone/Subs/'):
        return True
    if path.startswith(WS + 'Network/WorldSession') or path.startswith(WS + 'Game/Entities/Player'):
        return True
    return path == 'data/definitions/manifest.json'


def is_evidence(path):
    """A game or service file: its lane votes for the packets it names (the dev commands' raw debug packets do not)."""
    if path.startswith(WS + 'Game/Operations/DevCommands'):
        return False
    return (path.startswith(WS + 'Game/') or path.startswith('LandmarkEmulator.SocialServer/')
            or path.startswith('LandmarkEmulator.CommerceServer/') or path.startswith('LandmarkEmulator.WorldChannel/')
            or path.startswith('LandmarkEmulator.Shared/Game/'))


def scanned(path):
    return (path.endswith('.cs') and not path.startswith('LandmarkEmulator.Tests/')
            and not path.startswith('tools/') and not path.startswith('LandmarkEmulator.Protocol/Zone/Subs/')
            and os.path.basename(path) not in ('ZoneMessageOpcode.cs', 'ZoneBase.cs', 'ZoneFamilies.cs'))


def main():
    check = '--check' in sys.argv
    review = '--review' in sys.argv
    files = git_files()
    enum = opcode_enum()
    bases = zone_bases()
    subconsts, subnames = sub_constants(files)
    name_of = dict(bases)
    base_of_name = {v: k for k, v in bases.items()}
    # Legacy base-level names (ClaimsBase) and the enum names give each family its aliases for the comment scan.
    aliases = collections.defaultdict(set)
    for b, n in bases.items():
        aliases[b].add(n)
    for n, (b, s) in enum.items():
        if s is None:
            aliases[b].add(n)
            name_of.setdefault(b, re.sub(r'(Base|Wire)$', '', n))
    rows = client_rows()

    # ---- evidence -------------------------------------------------------------------------------------------
    # sites[(base, sub)] = {path: (weight, dirs)}; sub None = the family as a whole.
    sites = collections.defaultdict(dict)

    def site(base, sub, path, weight, direction=None):
        cur = sites[(base, sub)].get(path)
        w, dirs = cur if cur else (0, set())
        if direction:
            dirs = dirs | {direction}
        sites[(base, sub)][path] = (max(w, weight), dirs)

    texts = {p: read(p) for p in files if scanned(p)}
    split = {p: split_code(t) for p, t in texts.items()}

    # Message models: class -> (base, sub, dir or None)
    models = {}
    model_files = {}
    for p in files:
        if not (p.startswith('LandmarkEmulator.Protocol/Zone/Messages/') and p.endswith('.cs')):
            continue
        code = split[p][0]
        for m in re.finditer(r'\[ZoneMessage\(([^\]]*)\)\]\s*(?:\[[^\]]*\]\s*)*(?:public|internal)\s+(?:sealed\s+|abstract\s+|partial\s+)*'
                             r'(?:class|record)\s+(\w+)', code):
            args, cls = m.group(1), m.group(2)
            d = 'S>C' if 'Direction.ToClient' in args else 'C>S' if 'Direction.ToServer' in args else None
            mo = re.search(r'ZoneMessageOpcode\.(\w+)', args)
            mb = re.search(r'ZoneBase\.(\w+)', args)
            if mo and mo.group(1) in enum:
                b, s = enum[mo.group(1)]
            elif mb and mb.group(1) in base_of_name:
                b = base_of_name[mb.group(1)]
                ms = re.search(r'(\w+Sub)\.(\w+)', args)
                mn = re.search(r'Sub\s*=\s*(0x[0-9A-Fa-f]+|\d+)|,\s*(0x[0-9A-Fa-f]+|\d+)\s*[,)]', args + ')')
                s = subconsts.get(ms.group(1) + '.' + ms.group(2)) if ms else (num(mn.group(1) or mn.group(2)) if mn else None)
            else:
                continue
            models[cls] = (b, s, d)
            model_files[cls] = p
            site(b, s, p, 3, d)

    # const index: 'Class.Name' and per-file bare names -> value
    const_index = {}
    const_file = {}
    local_consts = {}
    for p, (code, _) in split.items():
        classes = re.findall(r'\b(?:class|struct|record|interface)\s+(\w+)', code)
        cls = classes[0] if classes else os.path.basename(p).split('.')[0]
        for m in re.finditer(r'\bconst\s+(?:byte|ushort|uint|int|short|sbyte)\s+(\w+)\s*=\s*(0x[0-9A-Fa-f]+|\d+)\s*;', code):
            const_index[cls + '.' + m.group(1)] = num(m.group(2))
            const_file[cls + '.' + m.group(1)] = p
            local_consts.setdefault(p, {})[m.group(1)] = num(m.group(2))

    alias_base = {}
    for b, names in aliases.items():
        for n in names:
            alias_base.setdefault(n, b)
    alias_re = re.compile(r'\b(' + '|'.join(sorted(map(re.escape, alias_base), key=len, reverse=True))
                          + r')\b(?:\s*\(?0x([0-9A-Fa-f]+)\)?)?[\s,:]+(?:sub(?:-opcode)?\s+)?(0x[0-9A-Fa-f]{1,4})\b')
    model_re = re.compile(r'\b(' + '|'.join(sorted(models, key=len, reverse=True)) + r')\b') if models else None
    family_of_file = {}
    for p, (code, comments) in split.items():
        fams = set()
        handled = set()
        for m in re.finditer(r'ZoneMessageOpcode\.(\w+)', code):
            if m.group(1) not in enum:
                continue
            b, s = enum[m.group(1)]
            before = code[max(0, m.start() - 40):m.start()]
            if '[ZoneMessageHandler(' in before:
                d = 'C>S'
                handled.add((b, s))
            elif '[ZoneMessage(' in before:
                d = None
            else:
                tail = code[max(0, m.start() - 160):m.start()]
                d = 'S>C' if re.search(r'(Enqueue\w*|Send\w*|Build)\s*\([^;]*$', tail) else None
            fams.add(b)
            site(b, s, p, 3, d)
            if s is not None:
                site(b, None, p, 3, d)
        for m in re.finditer(r'ZoneBase\.(\w+)', code):
            if m.group(1) in base_of_name:
                fams.add(base_of_name[m.group(1)])
                site(base_of_name[m.group(1)], None, p, 3)
        for m in re.finditer(r'\b(\w+Sub)\.(\w+)', code):
            key = m.group(1) + '.' + m.group(2)
            if key in subconsts and m.group(1)[:-3] in base_of_name:
                b = base_of_name[m.group(1)[:-3]]
                fams.add(b)
                site(b, subconsts[key], p, 3)
        for cls in sorted(set(model_re.findall(code))) if model_re else ():
            b, s, d = models[cls]
            if model_files[cls] != p:
                fams.add(b)
                site(b, s, p, 3, d)
                if s is not None:
                    site(b, None, p, 3, d)
        # Comments that name "<Family> [0xBASE] [sub] 0xNN".
        for m in alias_re.finditer(comments):
            b = alias_base[m.group(1)]
            v = int(m.group(3), 16)
            if v != b and (m.group(2) is None or int(m.group(2), 16) == b):
                site(b, v, p, 1)
        family_of_file[p] = fams
        # A single-family file: its sub constants and its sub switch's case labels are subs of that family.
        if len(fams) == 1:
            (b,) = fams
            for m in re.finditer(r'\bconst\s+(?:byte|ushort|uint|int|short|sbyte)\s+(\w*Sub\w*)\s*=\s*(0x[0-9A-Fa-f]+|\d+)\s*;', code):
                site(b, num(m.group(2)), p, 3)
            for sw in re.finditer(r'switch\s*\(\s*[\w.]*(?:[sS]ub(?:Opcode)?)\s*\)\s*\{', code):
                depth, k = 1, sw.end()
                while k < len(code) and depth:
                    depth += {'{': 1, '}': -1}.get(code[k], 0)
                    k += 1
                for c in re.finditer(r'\bcase\s+(?:\((?:byte|ushort|uint|int)\))?\s*([\w.]+)\s*:', code[sw.end():k]):
                    label = c.group(1)
                    if re.fullmatch(r'0x[0-9A-Fa-f]+|\d+', label):
                        site(b, num(label), p, 3, 'C>S' if (b, None) in handled or p.startswith(WS + 'Network/Handlers/') else None)
                        continue
                    key = label if label.count('.') else None
                    parts = label.split('.')
                    key = '.'.join(parts[-2:]) if len(parts) >= 2 else None
                    v = const_index.get(key) if key else None
                    if v is None and len(parts) == 1:
                        cand = local_consts.get(p, {}).get(label)
                        v = cand
                    if v is not None:
                        site(b, v, p, 3, 'C>S')
                        f = const_file.get(key) if key else None
                        if f and f != p and is_evidence(f):
                            site(b, v, f, 3, 'C>S')
                    elif len(parts) >= 2 and key in subconsts:
                        site(b, subconsts[key], p, 3, 'C>S')

    # ---- the packet rows -----------------------------------------------------------------------------------
    file_lane = {}
    for p in files:
        lane = product_lane(p)
        if lane:
            file_lane[p] = lane

    def family_name(b):
        return bases.get(b) or name_of.get(b) or '0x%X' % b

    def vote(b, sub_sites, bonus_lane):
        score = collections.Counter()
        for p, (w, _) in sub_sites.items():
            if is_evidence(p) and file_lane.get(p) and file_lane[p] != 'core':
                score[file_lane[p]] += w
        if bonus_lane and score.get(bonus_lane):
            score[bonus_lane] += 2
        if not score:
            return None
        best = max(score.values())
        tied = [l for l in LANES if score.get(l) == best]
        return bonus_lane if bonus_lane in tied else tied[0]

    def handler_lane(by_file):
        """A family that no game file names: the lane of the folder its handler is in (Core: the client-state and
        zone-in groups, L12)."""
        score = collections.Counter()
        for p in by_file:
            if p.startswith(WS + 'Network/Handlers/') and p.endswith('.cs'):
                rel = p[len(WS + 'Network/Handlers/'):]
                if '/' not in rel:
                    lane = FLAT_HANDLERS.get(os.path.basename(p)[:-3])
                elif rel.startswith('Core/'):
                    lane = 'L13' if rel.startswith('Core/CommandHandler') else 'L12'
                else:
                    lane = game_lane(WS + 'Game/%s/x.cs' % rel.split('/')[0])
                if lane and lane != 'core':
                    score[lane] += 1
        return score.most_common(1)[0][0] if score else None

    fam_owner = {}
    all_bases = {r[0] for r in rows} | {b for (b, s) in sites} | set(bases)
    for b in sorted(all_bases):
        fam = family_name(b)
        if fam in LANE_FAMILIES:
            fam_owner[b] = LANE_FAMILIES[fam]
        else:
            fam_owner[b] = vote(b, sites.get((b, None), {}), None) or handler_lane(sites.get((b, None), {})) or 'core'

    def sub_owner(b, s):
        fam = family_name(b)
        if (fam, s) in SUB_OVERRIDES:
            return SUB_OVERRIDES[(fam, s)]
        if fam in FAMILY_FIXED or LANE_FAMILIES.get(fam) == 'core':
            return fam_owner[b]
        return vote(b, sites.get((b, s), {}), fam_owner[b]) or fam_owner[b]

    out_rows = {}
    widths = {}
    for b, fname, width, sub, d, server_name in rows:
        widths[b] = width
        dirs = ['C>S', 'S>C'] if d == 'both' else [d]
        for dd in dirs:
            out_rows[(b, sub, dd)] = (server_name, 'client')
    # Subs the server names that the client tables do not list (server-to-server values, or a gap in the tables).
    for (b, s), by_file in sites.items():
        if s is None:
            continue
        if not any(k[0] == b and k[1] == s for k in out_rows):
            if not any(is_evidence(p) or p.startswith(WS + 'Network/') or p.startswith('LandmarkEmulator.Protocol/')
                       for p in by_file):
                continue
            dirs = set()
            code_hit = any(w >= 3 for (w, _) in by_file.values())
            if not code_hit:
                continue
            for _, ds in by_file.values():
                dirs |= ds
            for dd in sorted(dirs) or ['-']:
                out_rows[(b, s, dd)] = (next((n for n, v in enum.items() if v == (b, s)), ''), 'server')
    enum_name = {}
    for n, v in enum.items():
        enum_name.setdefault(v, n)

    lines = []
    fam_rows = collections.defaultdict(list)
    for (b, s, d) in sorted(out_rows, key=lambda k: (k[0], -1 if k[1] is None else k[1], k[2])):
        server_name, source = out_rows[(b, s, d)]
        fam = family_name(b)
        sname = server_name or (subnames.get(fam, {}).get(s, '') if s is not None else '') or enum_name.get((b, s), '')
        owner = fam_owner[b] if s is None else sub_owner(b, s)
        by_file = sites.get((b, s), {}) if s is not None else {}
        paths = sorted(p for p, (w, dirs) in by_file.items() if not dirs or d in dirs or d == '-')
        lines.append((b, fam, '-' if s is None else '0x%X' % s, sname, d, owner, source, ','.join(paths)))
        fam_rows[b].append(owner)
    # One family row per base (sub '*'): the family's own lane and its base-level sites.
    fam_lines = []
    for b in sorted({l[0] for l in lines} | {b for (b, s) in sites if s is None and b in fam_owner}):
        by_file = sites.get((b, None), {})
        fam_lines.append((b, family_name(b), '*', '', '*', fam_owner[b], 'family', ','.join(sorted(by_file))))
    all_lines = sorted(lines + fam_lines, key=lambda l: (l[0], 0 if l[2] == '*' else 1,
                                                          -1 if l[2] == '-' else int(l[2], 16) if l[2] != '*' else -2, l[4]))

    head = ['# packet-owners.tsv: the lane that owns each zone packet (base, sub, direction) of the server rework',
            '# (rewrite step W0.8; docs/refactor-plan.md "The lanes"). The owner writes the model and its handler; another',
            '# lane that sends or reads it converts its own sites once the model exists, or the Phase 5 sweep W3.1 does.',
            '# Written first by tools/refactor/lane_owners.py (its header says how an owner is chosen); checked by',
            '# tools/refactor/lane_check.py. Lanes never edit this file; the orchestrator does.',
            '#',
            '# Columns:',
            '#   base      the family base (u16, 0x10C = wire bytes 0C 01)',
            '#   family    the family name (ZoneBase, else the server enum name without Base)',
            '#   sub       the sub-opcode; "*" = the family row (its own lane: the [ZoneFamily] class, the legacy handler',
            '#             and SubRequest retirement), "-" = a family without sub-opcodes or a client class without one',
            '#   name      the server enum name or the generated <Family>Sub constant name of the sub',
            '#   dir       C>S (the client sends it), S>C (the server sends it), "-" (id table only), "*" (family row)',
            '#   owner     L1a..L12, L13 (Command 0x1E, Phase 5), TrackD, or core (no Phase 4 lane: a core or tail step)',
            '#   source    client (the 0.695 sub table, Tests/Data/client-subs-695.tsv), server (only the server names',
            '#             it), family (the family row)',
            '#   files     the product files that send, read or name it (for a family row: its base-level sites)',
            'base\tfamily\tsub\tname\tdir\towner\tsource\tfiles']
    packet_text = '\n'.join(head + ['0x%X\t%s\t%s\t%s\t%s\t%s\t%s\t%s' % l for l in all_lines]) + '\n'

    # ---- file lanes ------------------------------------------------------------------------------------------
    owner_of = {(l[0], l[2], l[4]): l[5] for l in all_lines}

    def row_owner(b, s, d=None):
        if s is None:
            return fam_owner.get(b, 'core')
        key = '0x%X' % s
        for dd in ([d] if d else []) + ['C>S', 'S>C', '-']:
            if (b, key, dd) in owner_of:
                return owner_of[(b, key, dd)]
        return sub_owner(b, s) if b in fam_owner else 'core'

    lanes = {}
    for p in files:
        if is_core_named(p):
            lanes[p] = 'core'
        elif p in file_lane:
            lanes[p] = file_lane[p]
    # Protocol models and records
    for cls, (b, s, d) in models.items():
        p = model_files[cls]
        if p not in lanes:
            lanes[p] = row_owner(b, s, d)
    for p in files:
        if p.startswith('LandmarkEmulator.Protocol/Zone/Records/'):
            rel = p[len('LandmarkEmulator.Protocol/Zone/'):]
            lane = next((l for k, l in RECORD_FILES.items() if rel == k or (k.endswith('/') and rel.startswith(k))), 'core')
            lanes.setdefault(p, lane)
        elif p.startswith('LandmarkEmulator.Protocol/Zone/Messages/') and p not in lanes:
            # A model file without a [ZoneMessage] class (a record or helper of its family folder): the folder's lane.
            folder = p.rsplit('/', 1)[0]
            sib = collections.Counter(lanes[q] for q in lanes if q.rsplit('/', 1)[0] == folder and q != p)
            fam = folder.rsplit('/', 1)[1]
            if folder.endswith('/Raw'):
                lanes[p] = 'core'
            elif sib:
                lanes[p] = sib.most_common(1)[0][0]
            else:
                lanes[p] = LANE_FAMILIES.get(fam, fam_owner.get(base_of_name.get(fam), 'core'))
    # Handlers: the family they handle
    handled_by = collections.defaultdict(list)
    for p in files:
        if not p.startswith(WS + 'Network/Handlers/') or p in lanes:
            continue
        rel = p[len(WS + 'Network/Handlers/'):]
        stem = os.path.basename(p).split('.')[0]
        if '/' not in rel:
            lanes[p] = FLAT_HANDLERS.get(stem, 'core') if p.endswith('.cs') else 'core'
            continue
        module = rel.split('/')[0]
        if module == 'Core':
            # PLAN 5.1: Core/ is L12's, except the Command switch's files (L13). A sub of a cross-module family that
            # another lane owns has its handler in a part file in that lane's folder (pre-Phase-4 fixups).
            lanes[p] = 'L13' if stem == 'CommandHandler' else 'L12'
            continue
        if not p.endswith('.cs'):
            lanes[p] = game_lane(WS + 'Game/%s/x.cs' % module) or 'core'
            continue
        code = split[p][0]
        votes = collections.Counter()
        for m in re.finditer(r'\[ZoneMessageHandler(?:\(ZoneMessageOpcode\.(\w+)\))?\]\s*(?:public\s+)?static\s+\w+\s+\w+\s*\(\s*\w+\s+\w+\s*,\s*(\w+)', code):
            if m.group(1) and m.group(1) in enum:
                b, s = enum[m.group(1)]
            elif m.group(2) in models:
                b, s, _ = models[m.group(2)]
            else:
                continue
            votes[row_owner(b, s, 'C>S')] += 1
            handled_by[p].append((m.group(1) or m.group(2), row_owner(b, s, 'C>S')))
        for m in re.finditer(r'\[ZonePreDispatch', code):
            votes[game_lane(WS + 'Game/%s/x.cs' % module)] += 1
        if votes:
            lane = votes.most_common(1)[0][0]
        else:
            lane = game_lane(WS + 'Game/%s/x.cs' % module)
        lanes[p] = lane or 'core'

    # Tests
    ident_lane = {}
    ident_count = collections.Counter()
    for p, (code, _) in split.items():
        lane = lanes.get(p)
        if not lane or lane == 'core':
            continue
        for name in set(re.findall(r'\b(?:class|struct|record|enum|interface)\s+(\w+)', code)):
            if name in GENERIC_NAMES or len(name) < 4:
                continue
            if ident_lane.get(name, lane) != lane:
                ident_lane[name] = None
            else:
                ident_lane[name] = lane
    ident_lane = {k: v for k, v in ident_lane.items() if v}
    ident_re = re.compile(r'\b(' + '|'.join(sorted(map(re.escape, ident_lane), key=len, reverse=True)) + r')\b')
    module_lane = {}
    for f, stems, lane in GAME_RULES:
        if stems is None and f.startswith('Game/'):
            module_lane.setdefault(f.split('/')[1], lane)
    test_votes = {}
    for p in files:
        if not p.startswith('LandmarkEmulator.Tests/') or p in lanes:
            continue
        rel = p[len('LandmarkEmulator.Tests/'):]
        top = rel.split('/')[0] if '/' in rel else ''
        if p in TEST_OVERRIDES:
            lanes[p] = TEST_OVERRIDES[p]
            continue
        if top == 'Golden':
            lanes[p] = golden_lane(rel, lanes, fam_owner, base_of_name, module_lane)
            continue
        if rel.startswith('Packets/Families/'):
            fam = os.path.basename(p).split('GoldenTests')[0]
            lanes[p] = LANE_FAMILIES.get(fam, fam_owner.get(base_of_name.get(fam), 'core'))
            continue
        if not p.endswith('.cs') or top in TEST_CORE_DIRS or top == '' or rel in TEST_CORE_FILES:
            lanes[p] = 'core'
            continue
        code = split_code(read(p))[0]
        score = collections.Counter()
        for m in ident_re.finditer(code):
            score[ident_lane[m.group(1)]] += 1
        for m in re.finditer(r'\bGame\.(\w+)\.', code):
            if m.group(1) in module_lane and module_lane[m.group(1)] != 'core':
                score[module_lane[m.group(1)]] += 1
        test_votes[p] = score
        if not score:
            lanes[p] = 'core'
        else:
            best = max(score.values())
            lanes[p] = next(l for l in LANES if score.get(l) == best)
    for p in files:
        lanes.setdefault(p, 'core')

    # Add rules: every folder rule of ADD_RULES, plus the family folders of each lane (models, family goldens,
    # handler module folders).
    add_rules = list(ADD_RULES)
    fam_lanes = collections.defaultdict(set)
    for l in all_lines:
        if l[5] not in ('core',):
            fam_lanes[l[1]].add(l[5])
    for fam in sorted(fam_lanes):
        if fam.startswith('0x'):
            continue
        ls = ','.join(sorted(fam_lanes[fam], key=LANES.index))
        add_rules.append(('LandmarkEmulator.Protocol/Zone/Messages/%s/' % fam, ls))
        add_rules.append(('LandmarkEmulator.Tests/Golden/Packets/%s/' % fam, ls))
    for f, stems, lane in GAME_RULES:
        if f.startswith('Game/') and f.count('/') == 1 and lane != 'core':
            add_rules.append((WS + 'Network/Handlers/%s/' % f.split('/')[1], lane))
    merged = collections.OrderedDict()
    for folder, ls in add_rules:
        cur = merged.get(folder)
        if cur == '*' or ls == '*':
            merged[folder] = '*'
        else:
            merged[folder] = ','.join(sorted(set((cur.split(',') if cur else []) + ls.split(',')), key=LANES.index))

    lane_head = ['# lanes.tsv: the lane that owns every tracked file of the repository, product and test files (rewrite step',
                 '# W0.8; docs/refactor-plan.md "The lanes"). A lane branch edits only its own files and adds files only in its',
                 '# folders; tools/refactor/lane_check.py checks it. "core" = no lane edits the file (the shared protocol tables,',
                 '# the session and the Player, the build files, the other projects, tools, docs). Written first by',
                 '# tools/refactor/lane_owners.py; after a lane merges, the orchestrator records its new, moved and deleted files',
                 '# with `lane_check.py --lane <lane> --record`. Lanes never edit this file.',
                 '#',
                 '# Two kinds of row:',
                 '#   <path>\\t<lane>          a file and its one owner',
                 '#   <folder>/\\t<lanes>      a folder where these lanes (comma-separated; "*" = every lane) may add new files,',
                 '#                           besides the folders where they own a file',
                 'path\tlane']
    body = ['%s\t%s' % (folder, ls) for folder, ls in merged.items()]
    body += ['%s\t%s' % (p, lanes[p]) for p in files]
    lanes_text = '\n'.join(lane_head + body) + '\n'

    changed = []
    for rel, text in ((OUT_PACKETS, packet_text), (OUT_LANES, lanes_text)):
        path = os.path.join(REPO, rel)
        old = open(path, encoding='utf-8').read() if os.path.exists(path) else None
        if old != text:
            changed.append(rel)
            if not check:
                with open(path, 'w', encoding='utf-8', newline='\n') as f:
                    f.write(text)
    if review:
        for l in all_lines:
            if l[2] not in ('*',) and l[5] != fam_owner.get(l[0]):
                print('review: 0x%X %s sub %s %s %s -> %s (family %s)' % (l[0], l[1], l[2], l[3], l[4], l[5], fam_owner[l[0]]))
        for p in sorted(handled_by):
            for what, owner in handled_by[p]:
                if owner != lanes[p]:
                    print('handler: %s (%s) handles %s, owned by %s' % (p, lanes[p], what, owner))
        for p, score in sorted(test_votes.items()):
            print('test: %-70s %-5s %s' % (p, lanes[p], dict(score.most_common(4))))
    if check:
        if changed:
            print('would change: ' + ', '.join(changed))
            return 1
        print('up to date')
        return 0
    print('wrote ' + (', '.join(changed) if changed else 'nothing (up to date)'))
    return 0


def golden_lane(rel, lanes, fam_owner, base_of_name, module_lane):
    parts = rel.split('/')
    area = parts[1] if len(parts) > 2 else ''
    if len(parts) <= 2 or area in GOLDEN_CORE_DIRS or parts[-1] == 'README.md' and len(parts) == 3:
        return 'core'
    if area == 'Packets':
        fam = parts[2]
        return LANE_FAMILIES.get(fam, fam_owner.get(base_of_name.get(fam), 'core'))
    if area == 'Sweep':
        m = re.match(r'0x([0-9A-F]{4})', parts[2])
        return fam_owner.get(int(m.group(1), 16), 'core') if m else 'core'
    if area == 'Handlers':
        # The handler-table golden (Tests/Handlers/HandlerTableGoldenTests.cs, since the pre-Phase-4 fixups): one file
        # per family, 0x<base>-<Family>.txt (the family's lane), and 0x<base>-<Family>-<lane>.txt for the lines of the
        # subs another lane owns (packet-owners.tsv); PreDispatch.txt and the README are core.
        m = re.match(r'0x([0-9A-F]{4})-[A-Za-z0-9]+(?:-(%s))?\.txt$' % '|'.join(LANES), parts[2])
        return (m.group(2) or fam_owner.get(int(m.group(1), 16), 'core')) if m else 'core'
    if area == 'DevCommands':
        return 'L12'
    if area == 'Definitions':
        if parts[2] == 'Tables' and len(parts) == 5:
            module, cls = parts[3], parts[4].split('.')[0]
            lane = game_lane(WS + 'Game/%s/%s.cs' % (module, cls)) if module in module_lane else None
            return lane or 'core'
        return {'Achievements': 'L4', 'ItemDefinitions': 'L5'}.get(parts[2], 'core')
    return 'core'


if __name__ == '__main__':
    sys.exit(main())

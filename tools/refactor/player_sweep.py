#!/usr/bin/env python3
"""The Player sweep of rewrite step P5 (docs/refactor-plan.md, "The Player entity"): the per-module type swap
WorldSession -> Player in game code. Written and self-tested in step P4; the module lanes run it on their own files.

What it changes, in the code only (comments, strings and character literals are left alone, except the cref="..."
references of doc comments, which follow the code):

  1. WorldSession -> Player wherever the type is named: parameters, fields, locals, records, dictionary keys, lambda
     parameter types, patterns ("is WorldSession x"), casts, generic arguments.
  2. WorldSession.<static member> -> its new home ([statics] of tools/refactor/player_sweep.txt), e.g.
     WorldSession.RemoteFrameOffset -> WorldFrame.RemoteOffset.
  3. The calls of the renamed Player twins ([twins]): PlayerManager.InZone( -> PlayerManager.InZonePlayers( and the
     others; in the twin's own class (the files that declare it) also the unqualified uses, the declaration included.
  4. Every "// TWIN (P5)" line of the swept files is mirrored into the "// BRIDGE (P6)" of the method it forwarded to:
     the types Player <-> WorldSession, the conversions AsPlayers <-> AsSessions and ToPlayers <-> ToSessions, and a
     renamed twin's two names swap. Before the sweep the method holds the code and the twin forwards to it; after it
     the method (now Player-typed, under the twin's name if it has one) holds the code and the old signature is the
     bridge, until step P6 deletes the bridges.
  5. "// BRIDGE (P6)" lines are never changed.
  Since step P6 no twin or bridge is left in the code and [twins] is empty (the twins have their methods' names
  again), so rules 3 to 5 change nothing; they stay, with their self-test, for the record. A sweep of code merged in
  from the 0.695 branch is rules 1 and 2. Since step P6 there is no conversion between Player and WorldSession either:
  where a type swap leaves a session where a Player is needed, write x.Player (and player.Session the other way).

Left alone and listed for review: new WorldSession(...), typeof(WorldSession), nameof(WorldSession...) and a static
member without a home. Also listed (nothing changed): the lines a type swap can make behave differently or fail to
compile, which the sweeping agent checks by hand: ReferenceEquals / Equals, "object" on a line that names Player, a
cast of a method group to a delegate type (another module's method may still take a WorldSession: use an explicitly
typed lambda then) and string interpolation of a Player variable (it prints differently than its session). Only the
files that change are reviewed. Variable names stay ("session": the optional step P8 renames them).

The rest of a sweep is compile-error driven (4 sec. c, P5): build, fix what the compiler lists in the module's own files,
build again. Typical fixes: a "==" between a not yet swept WorldSession value and a Player (cast the session side:
"(Player)x == player"), a generic call whose type argument is inferred from both kinds ("Contains((Player)x)").

Refused: files outside LandmarkEmulator.WorldServer/Game/, and Game/Entities/ (the Player itself; step P6). The handlers
under Network/ keep WorldSession as their first parameter (docs/refactor-plan.md, "Handlers").

  python tools/refactor/player_sweep.py --module Combat             # dry run: what would change, and the review list
  python tools/refactor/player_sweep.py --module Combat --apply     # write the files (BOM and line endings kept)
  python tools/refactor/player_sweep.py --check PATH...             # exit 1 when anything would still change
  python tools/refactor/player_sweep.py --self-test                 # the rules on built-in samples; prints N passed

PATH: files or folders under LandmarkEmulator.WorldServer/Game; --module NAME: the files tools/refactor/module_map.json
gives the module (repeatable).
"""
import argparse
import json
import os
import re
import sys

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
TABLES = os.path.join(REPO, 'tools', 'refactor', 'player_sweep.txt')
FACADE = os.path.join(REPO, 'tools', 'refactor', 'player_facade.txt')
MODULE_MAP = os.path.join(REPO, 'tools', 'refactor', 'module_map.json')
GAME = 'LandmarkEmulator.WorldServer/Game/'
REFUSED = ('LandmarkEmulator.WorldServer/Game/Entities/',)

TWIN_MARK = '// TWIN (P5)'
BRIDGE_MARK = '// BRIDGE (P6)'

# Conversions of PlayerBridges and their mirror images.
MIRROR_WORDS = {'Player': 'WorldSession', 'WorldSession': 'Player',
                'AsPlayers': 'AsSessions', 'AsSessions': 'AsPlayers',
                'ToPlayers': 'ToSessions', 'ToSessions': 'ToPlayers'}


# ---- tables ---------------------------------------------------------------------------------------------------------

def read_sections(path):
    """[section] -> list of rows (each a list of whitespace-separated fields; '#' starts a comment)."""
    sections, current = {}, None
    with open(path, encoding='utf-8') as f:
        for raw in f:
            line = raw.split('#', 1)[0].strip()
            if not line:
                continue
            if line.startswith('[') and line.endswith(']'):
                current = sections.setdefault(line[1:-1], [])
            else:
                current.append(line.split())
    return sections


class Tables:
    def __init__(self, twins, statics, player_members):
        self.twins = twins                    # list of (class, method, twin, form)
        self.statics = statics                # member -> home
        self.player_members = player_members  # names the Player has (for crefs)

    @staticmethod
    def load():
        s = read_sections(TABLES)
        twins = [tuple(r[:4]) for r in s.get('twins', [])]
        statics = {r[0]: r[1] for r in s.get('statics', [])}
        members = set()
        for name, rows in read_sections(FACADE).items():
            if name != 'session-only':
                members.update(r[0] for r in rows)
        return Tables(twins, statics, members)


# ---- lexer ----------------------------------------------------------------------------------------------------------

NL, BACKSLASH = chr(10), chr(92)

def segments(text):
    """Splits C# source into (kind, text) pieces that join back to the text: code, comment, doc (///), string, char.
    The holes of an interpolated string are code (split again); a raw string literal is one string."""
    out = []
    i, n, start = 0, len(text), 0

    def flush(upto):
        if upto > start:
            out.append(('code', text[start:upto]))

    while i < n:
        c = text[i]
        if c == '/' and text.startswith('//', i):
            flush(i)
            j = text.find(NL, i)
            j = n if j < 0 else j
            out.append(('doc' if text.startswith('///', i) else 'comment', text[i:j]))
            i = start = j
        elif c == '/' and text.startswith('/*', i):
            flush(i)
            j = text.find('*/', i + 2)
            j = n if j < 0 else j + 2
            out.append(('comment', text[i:j]))
            i = start = j
        elif c == "'":
            flush(i)
            j = i + 1
            while j < n and text[j] != "'" and text[j] != NL:
                j += 2 if text[j] == BACKSLASH else 1
            out.append(('char', text[i:j + 1]))
            i = start = j + 1
        elif c in '$@"' and re.match(r'(?:\$+@?|@\$+|@)?"', text[i:i + 8]):
            flush(i)
            i = start = lex_string(text, i, out)
        else:
            i += 1
    flush(n)
    return out


def lex_string(text, i, out):
    """Appends the pieces of the string literal at i to out; returns the index after it."""
    n = len(text)
    m = re.match(r'(\$*@?\$*)("+)', text[i:])
    prefix, quotes = m.group(1), m.group(2)
    if len(quotes) >= 3:                                            # raw string literal: one piece
        close = text.find(quotes, i + len(prefix) + len(quotes))
        j = n if close < 0 else close + len(quotes)
        out.append(('raw', text[i:j]))
        return j
    verbatim, interpolated = '@' in prefix, '$' in prefix
    j = i + len(prefix) + 1
    piece = i
    while j < n:
        ch = text[j]
        if verbatim and text.startswith('""', j):
            j += 2
        elif not verbatim and ch == BACKSLASH:
            j += 2
        elif ch == '"':
            j += 1
            break
        elif not verbatim and ch == NL:
            break                                                  # unterminated: stop at the line end
        elif interpolated and (text.startswith('{{', j) or text.startswith('}}', j)):
            j += 2
        elif interpolated and ch == '{':
            out.append(('string', text[piece:j + 1]))
            k = hole_end(text, j + 1)
            out.extend(segments(text[j + 1:k]))
            piece, j = k, k + 1                                     # the closing brace starts the next piece
        else:
            j += 1
    out.append(('string', text[piece:j]))
    return j


def hole_end(text, i):
    """Index of the '}' that closes an interpolation hole starting at i (nested braces, strings and chars skipped)."""
    depth, n = 0, len(text)
    while i < n:
        c = text[i]
        if c == "'" or (c in '$@"' and re.match(r'(?:\$+@?|@\$+|@)?"', text[i:i + 8])):
            if c == "'":
                j = i + 1
                while j < n and text[j] != "'":
                    j += 2 if text[j] == BACKSLASH else 1
                i = j + 1
            else:
                i = lex_string(text, i, [])
            continue
        if c == '{':
            depth += 1
        elif c == '}':
            if depth == 0:
                return i
            depth -= 1
        i += 1
    return n


# ---- the rules ------------------------------------------------------------------------------------------------------

class Result:
    def __init__(self):
        self.counts = {'type': 0, 'static': 0, 'rename': 0, 'twin': 0, 'cref': 0}
        self.review = []        # (line number, reason, line text)

    def changed(self):
        return any(self.counts.values())


OWNER_DECL = r'\b(?:class|struct|record|interface)\s+{}\b'
PROTECT = '\x00'


def owner_classes(text, tables):
    """The twin classes this file declares (a partial file of the class counts)."""
    return {cls for cls, _, _, _ in tables.twins if re.search(OWNER_DECL.format(re.escape(cls)), text)}


def rename_pairs(tables, owners):
    """(regex, replacement) for the twin call renames of a file: qualified everywhere, unqualified in the owner class."""
    pairs = []
    for cls, method, twin, _ in tables.twins:
        pairs.append((re.compile(r'\b(' + re.escape(cls) + r'\s*\.\s*)' + re.escape(method) + r'\b'), r'\g<1>' + twin))
        if cls in owners:
            # Not after '.' (another object's member) and not a named argument ("Snapshot: x").
            pairs.append((re.compile(r'(?<![\w.])' + re.escape(method) + r'\b(?!\s*:(?!:))'), twin))
    return pairs


def sweep_code(code, tables, renames, res, review_at):
    def keep(m, why):
        review_at(m.start(), why)
        return m.group(0).replace('WorldSession', PROTECT + 'WS')

    code = re.sub(r'\bnew\s+WorldSession\s*\(', lambda m: keep(m, 'new WorldSession(...): left as it is'), code)
    code = re.sub(r'\btypeof\s*\(\s*WorldSession\s*\)', lambda m: keep(m, 'typeof(WorldSession): left as it is'), code)
    code = re.sub(r'\bnameof\s*\(\s*WorldSession\b', lambda m: keep(m, 'nameof(WorldSession...): left as it is'), code)

    # A namespace-qualified name (LandmarkEmulator.WorldServer.Network.WorldSession): the Player's namespace is a
    # global using, so the plain name is enough.
    code = re.sub(r'(?<![\w.])(?:global::)?(?:[A-Za-z_]\w*\.)*Network\.(?=WorldSession\b)', '', code)

    def static(m):
        name = m.group(2)
        home = tables.statics.get(name)
        if home is None:
            review_at(m.start(), 'WorldSession.%s has no home in player_sweep.txt [statics]: left as it is' % name)
            return PROTECT + 'WS' + m.group(1) + name
        res.counts['static'] += 1
        return home

    code = re.sub(r'\bWorldSession(\s*\.\s*)([A-Za-z_]\w*)', static, code)

    for rx, rep in renames:
        code, k = rx.subn(rep, code)
        res.counts['rename'] += k
    code, k = re.subn(r'\bWorldSession\b', 'Player', code)
    res.counts['type'] += k
    return code.replace(PROTECT + 'WS', 'WorldSession')


def sweep_cref(doc, tables, renames, res):
    def one(m):
        ref = m.group(2)
        new = ref
        mm = re.match(r'WorldSession(?:\.(\w+))?(.*)$', ref, re.S)
        if mm:
            member = mm.group(1)
            if member is None:
                new = 'Player' + mm.group(2)
            elif member in tables.statics:
                new = tables.statics[member] + mm.group(2)
            elif member in tables.player_members:
                new = 'Player.' + member + mm.group(2)
        for rx, rep in renames:
            new = rx.sub(rep, new)
        if new != ref:
            res.counts['cref'] += 1
        return m.group(1) + new + m.group(3)

    return re.sub(r'(cref=")([^"]*)(")', one, doc)


def mirror(line, tables, owners, res):
    words = dict(MIRROR_WORDS)
    for cls, method, twin, _ in tables.twins:
        if cls in owners:
            words[method], words[twin] = twin, method
    code, _, _ = line.partition(TWIN_MARK)
    rx = re.compile(r'\b(' + '|'.join(sorted(map(re.escape, words), key=len, reverse=True)) + r')\b')
    res.counts['twin'] += 1
    return rx.sub(lambda m: words[m.group(1)], code) + BRIDGE_MARK + line.partition(TWIN_MARK)[2]


REVIEW = [
    (re.compile(r'\bReferenceEquals\s*\('), 'ReferenceEquals: a Player and its session are different objects'),
    (re.compile(r'(?<![\w.])Equals\s*\(|(?<!\bstring)(?<!\bString)\.Equals\s*\('),
     'Equals: a Player and its session are different objects'),
    (re.compile(r'\bobject\b(?=.*\bPlayer\b)|\bPlayer\b(?=.*\bobject\b)'),
     'object: a Player handed on as object is no longer its session'),
    (re.compile(r'\((?:Action|Func)<[^()]*\bPlayer\b[^()]*>\)\s*[A-Za-z_][\w.]*\s*[,)]'),
     'a method group cast to a Player delegate: another module\'s method may still take a WorldSession'),
]


def marked(line, mark):
    """Does the line end in the marker comment after code (not a comment that only names the marker)?"""
    code, found, _ = line.partition(mark)
    return bool(found) and code.strip() != '' and not code.strip().startswith('//')


def sweep_text(text, path, tables):
    """Sweeps one file's text (LF line endings). Returns (new text, Result)."""
    res = Result()
    owners = owner_classes(text, tables)
    renames = rename_pairs(tables, owners)
    lines = text.split('\n')
    out_lines = []
    frozen = {}
    # Marker lines first: a bridge is never touched, a twin is mirrored; both stand in for themselves while the rest is
    # swept (a placeholder line the rules do not match). A marker counts after code only (a comment may name it).
    for idx, line in enumerate(lines):
        if marked(line, BRIDGE_MARK):
            frozen[idx] = line
            out_lines.append(PROTECT + 'LINE%d' % idx)
        elif marked(line, TWIN_MARK):
            frozen[idx] = mirror(line, tables, owners, res)
            out_lines.append(PROTECT + 'LINE%d' % idx)
        else:
            out_lines.append(line)
    body = '\n'.join(out_lines)

    line_starts = [0]
    for k, ch in enumerate(body):
        if ch == '\n':
            line_starts.append(k + 1)

    def line_of(offset):
        lo, hi = 0, len(line_starts) - 1
        while lo < hi:
            mid = (lo + hi + 1) // 2
            if line_starts[mid] <= offset:
                lo = mid
            else:
                hi = mid - 1
        return lo + 1

    pieces, offset = [], 0
    for kind, seg in segments(body):
        if kind == 'code':
            base = offset
            pieces.append(sweep_code(seg, tables, renames, res,
                                     lambda at, why, base=base: res.review.append((line_of(base + at), why))))
        elif kind == 'doc':
            pieces.append(sweep_cref(seg, tables, renames, res))
        else:
            if kind == 'raw' and 'WorldSession' in seg:
                res.review.append((line_of(offset), 'WorldSession inside a raw string literal: left as it is'))
            pieces.append(seg)
        offset += len(seg)
    new = ''.join(pieces)
    for idx, line in frozen.items():
        new = new.replace(PROTECT + 'LINE%d' % idx, line, 1)

    # Review the result: lines a type swap can change or break.
    player_vars = set(re.findall(r'\bPlayer\??\s+([a-z_]\w*)\b', new))
    hole = re.compile(r'\{\s*(' + '|'.join(map(re.escape, sorted(player_vars))) + r')\s*[},:]') if player_vars else None
    reviewed = {}
    for no, line in enumerate(new.split('\n'), 1):
        if BRIDGE_MARK in line or 'Player' not in line and 'Equals' not in line and 'object' not in line:
            continue
        code = line.split('//', 1)[0]
        for rx, why in REVIEW:
            if rx.search(code):
                reviewed.setdefault(no, []).append(why)
        if hole and '$"' in code and hole.search(code):
            reviewed.setdefault(no, []).append('interpolation of a Player variable: it prints differently than its session')
    new_lines = new.split('\n')
    res.review = sorted({(no, why) for no, why in res.review}
                        | {(no, why) for no, whys in reviewed.items() for why in whys})
    res.review = [(no, why, new_lines[no - 1].strip() if no - 1 < len(new_lines) else '') for no, why in res.review]
    return new, res


# ---- files ----------------------------------------------------------------------------------------------------------

def rel(path):
    return os.path.relpath(os.path.abspath(path), REPO).replace(os.sep, '/')


def files_of(args):
    found = []
    if args.module:
        with open(MODULE_MAP, encoding='utf-8') as f:
            files = json.load(f)['files']
        for module in args.module:
            hit = sorted(p for p, m in files.items() if m == module)
            if not hit:
                sys.exit('player_sweep: module %s has no files in module_map.json' % module)
            found.extend(hit)
    for p in args.paths:
        full = os.path.join(REPO, p) if not os.path.isabs(p) else p
        if os.path.isdir(full):
            for dp, _, fn in os.walk(full):
                found.extend(rel(os.path.join(dp, f)) for f in sorted(fn) if f.endswith('.cs'))
        elif os.path.isfile(full):
            found.append(rel(full))
        else:
            sys.exit('player_sweep: no such file or folder: %s' % p)
    out = []
    for p in dict.fromkeys(found):
        if not p.startswith(GAME) or p.startswith(REFUSED):
            sys.exit('player_sweep: refused %s (only LandmarkEmulator.WorldServer/Game/ outside Game/Entities/)' % p)
        out.append(p)
    return out


def read_file(path):
    raw = open(os.path.join(REPO, path), 'rb').read()
    bom = raw.startswith(b'\xef\xbb\xbf')
    text = raw[3:].decode('utf-8') if bom else raw.decode('utf-8')
    crlf = '\r\n' in text
    return text.replace('\r\n', '\n'), bom, crlf


def write_file(path, text, bom, crlf):
    if crlf:
        text = text.replace('\n', '\r\n')
    with open(os.path.join(REPO, path), 'wb') as f:
        f.write((b'\xef\xbb\xbf' if bom else b'') + text.encode('utf-8'))


def main():
    ap = argparse.ArgumentParser(description='The Player sweep (rewrite step P5).')
    ap.add_argument('paths', nargs='*')
    ap.add_argument('--module', action='append', default=[])
    ap.add_argument('--apply', action='store_true', help='write the files')
    ap.add_argument('--check', action='store_true', help='exit 1 when anything would still change')
    ap.add_argument('--self-test', action='store_true')
    args = ap.parse_args()
    if args.self_test:
        return self_test()
    if not args.paths and not args.module:
        ap.error('name files, folders or --module')
    tables = Tables.load()
    total = {'files': 0, 'changed': 0, 'review': 0}
    for path in files_of(args):
        text, bom, crlf = read_file(path)
        new, res = sweep_text(text, path, tables)
        total['files'] += 1
        if res.changed():
            total['changed'] += 1
            c = res.counts
            print('%s: %d type, %d static, %d rename, %d twin, %d cref' % (path, c['type'], c['static'], c['rename'],
                                                                          c['twin'], c['cref']))
            if args.apply:
                write_file(path, new, bom, crlf)
        for no, why, line in res.review if res.changed() else []:
            total['review'] += 1
            print('  review %s:%d: %s\n      %s' % (path, no, why, line))
    print('player_sweep: %d file(s), %d %s, %d line(s) to review'
          % (total['files'], total['changed'], 'changed' if args.apply else 'would change', total['review']))
    return 1 if args.check and total['changed'] else 0


# ---- self-test ------------------------------------------------------------------------------------------------------

def self_test():
    tables = Tables(
        twins=[('PlayerManager', 'InZone', 'InZonePlayers', 'twin'),
               ('PlayerManager', 'FindByGuid', 'FindPlayer', 'twin'),
               ('Props', 'ViewersOf', 'ViewersOfPlayers', 'twin'),
               ('ZoneSessions', 'All', 'AllPlayers', 'final')],
        statics={'RemoteFrameOffset': 'WorldFrame.RemoteOffset', 'ZoneDetails': 'WorldEntry.ZoneDetails',
                 'ActionSlotEmpty': 'Player.ActionSlotEmpty'},
        player_members={'Position', 'StreamsOnHold', 'EnqueueMessage'})
    cases = []

    def case(name, src, want, path='LandmarkEmulator.WorldServer/Game/Combat/Sample.cs', review=None):
        cases.append((name, src, want, path, review))

    case('types: parameters, locals, generics, patterns, casts, lambdas',
         'static void A(WorldSession session, List<WorldSession> all, Dictionary<WorldSession, uint> t)\n'
         '{\n    if (PlayerManager.FindByGuid(g) is WorldSession s && (WorldSession)o != null) Run((WorldSession x) => x);\n}\n',
         'static void A(Player session, List<Player> all, Dictionary<Player, uint> t)\n'
         '{\n    if (PlayerManager.FindPlayer(g) is Player s && (Player)o != null) Run((Player x) => x);\n}\n')
    case('comments and strings stay; crefs follow the code',
         '/// <see cref="WorldSession"/>, <see cref="WorldSession.Position"/>, <see cref="WorldSession.Link"/>\n'
         '// a WorldSession comment\n'
         'log.Info("WorldSession " + @"WorldSession" + \'W\'); /* WorldSession */\n',
         '/// <see cref="Player"/>, <see cref="Player.Position"/>, <see cref="WorldSession.Link"/>\n'
         '// a WorldSession comment\n'
         'log.Info("WorldSession " + @"WorldSession" + \'W\'); /* WorldSession */\n')
    case('interpolation holes are code, the text is not',
         'log.Info($"WorldSession {PlayerManager.InZone(z).Count} {{WorldSession}} {(x ? "a" : "WorldSession")}");\n',
         'log.Info($"WorldSession {PlayerManager.InZonePlayers(z).Count} {{WorldSession}} {(x ? "a" : "WorldSession")}");\n')
    case('statics move to their homes; unknown ones stay and are listed',
         'var a = WorldSession.RemoteFrameOffset; var b = WorldSession.ZoneDetails; var c = WorldSession.Nope;\n'
         'uint e = WorldSession.ActionSlotEmpty;\n',
         'var a = WorldFrame.RemoteOffset; var b = WorldEntry.ZoneDetails; var c = WorldSession.Nope;\n'
         'uint e = Player.ActionSlotEmpty;\n',
         review=['has no home'])
    case('new / typeof / nameof stay and are listed',
         'var s = new WorldSession(link); var t = typeof(WorldSession); var n = nameof(WorldSession.Position);\n',
         'var s = new WorldSession(link); var t = typeof(WorldSession); var n = nameof(WorldSession.Position);\n',
         review=['new WorldSession', 'typeof(WorldSession)', 'nameof(WorldSession'])
    case('twin calls renamed when qualified; other classes\' members of the same name are not',
         'foreach (WorldSession p in PlayerManager.InZone(z)) Other.InZone(z); x.InZone(z); InZone(z); ZoneSessions.All();\n'
         'var v = Props.ViewersOf(prop); var f = PlayerManager.FindByGuid;\n',
         'foreach (Player p in PlayerManager.InZonePlayers(z)) Other.InZone(z); x.InZone(z); InZone(z); ZoneSessions.AllPlayers();\n'
         'var v = Props.ViewersOfPlayers(prop); var f = PlayerManager.FindPlayer;\n')
    case('the owner class: declaration and unqualified uses renamed, the twin mirrored into the bridge',
         'public static partial class PlayerManager\n{\n'
         '    public static List<WorldSession> InZone(uint zone) { lock (sync) return players.Where(p => p.ZoneId == zone).ToList(); }\n'
         '    public static List<Player> InZonePlayers(uint zone) => InZone(zone).ToPlayers(); // TWIN (P5)\n'
         '    public static WorldSession FindByGuid(ulong guid) => players.FirstOrDefault(p => p.PlayerGuid == guid);\n'
         '    public static Player FindPlayer(ulong guid) => FindByGuid(guid); // TWIN (P5)\n'
         '    /// <see cref="InZone"/>\n'
         '    static void Use(WorldSession s) { var a = InZone(1); var b = Snapshot: 1; var c = x.InZone(2); }\n}\n',
         'public static partial class PlayerManager\n{\n'
         '    public static List<Player> InZonePlayers(uint zone) { lock (sync) return players.Where(p => p.ZoneId == zone).ToList(); }\n'
         '    public static List<WorldSession> InZone(uint zone) => InZonePlayers(zone).ToSessions(); // BRIDGE (P6)\n'
         '    public static Player FindPlayer(ulong guid) => players.FirstOrDefault(p => p.PlayerGuid == guid);\n'
         '    public static WorldSession FindByGuid(ulong guid) => FindPlayer(guid); // BRIDGE (P6)\n'
         '    /// <see cref="InZonePlayers"/>\n'
         '    static void Use(Player s) { var a = InZonePlayers(1); var b = Snapshot: 1; var c = x.InZone(2); }\n}\n',
         path='LandmarkEmulator.WorldServer/Game/Sessions/PlayerManager.cs')
    case('an overload twin mirrored: types, conversions and casts swap, the name stays',
         'internal static int ShowPose(WorldSession session, uint selection, IEnumerable<WorldSession> zone) => Show(session, zone);\n'
         'internal static int ShowPose(Player session, uint selection, IEnumerable<Player> zone) => ShowPose((WorldSession)session, selection, zone.AsSessions()); // TWIN (P5)\n'
         'internal static void Emote(Player session, IReadOnlyCollection<Player> zone) => Emote((WorldSession)session, zone.ToSessions()); // TWIN (P5)\n'
         'public static void Register(string name, Action<Player, string> run) => Register(name, (WorldSession session, string args) => run(session, args)); // TWIN (P5)\n',
         'internal static int ShowPose(Player session, uint selection, IEnumerable<Player> zone) => Show(session, zone);\n'
         'internal static int ShowPose(WorldSession session, uint selection, IEnumerable<WorldSession> zone) => ShowPose((Player)session, selection, zone.AsPlayers()); // BRIDGE (P6)\n'
         'internal static void Emote(WorldSession session, IReadOnlyCollection<WorldSession> zone) => Emote((Player)session, zone.ToPlayers()); // BRIDGE (P6)\n'
         'public static void Register(string name, Action<WorldSession, string> run) => Register(name, (Player session, string args) => run(session, args)); // BRIDGE (P6)\n')
    case('bridge lines are never touched',
         'public static void EnqueueToAll(this IEnumerable<WorldSession> s, IWritable m) => s.AsPlayers().EnqueueToAll(m); // BRIDGE (P6)\n',
         'public static void EnqueueToAll(this IEnumerable<WorldSession> s, IWritable m) => s.AsPlayers().EnqueueToAll(m); // BRIDGE (P6)\n')
    case('a namespace-qualified name loses its namespace',
         'LandmarkEmulator.WorldServer.Network.WorldSession a; global::LandmarkEmulator.WorldServer.Network.WorldSession b; Network.WorldSession c;\n',
         'Player a; Player b; Player c;\n')
    case('a comment that names a marker is no twin or bridge',
         '/// The twins (<c>// TWIN (P5)</c>) of WorldSession APIs.\n// see // BRIDGE (P6)\nWorldSession w;\n',
         '/// The twins (<c>// TWIN (P5)</c>) of WorldSession APIs.\n// see // BRIDGE (P6)\nPlayer w;\n')
    case('words that only contain the name are not types',
         'var PlayerWorldSessionMap = 1; WorldSessions x; MyWorldSession y; worldSession z;\n',
         'var PlayerWorldSessionMap = 1; WorldSessions x; MyWorldSession y; worldSession z;\n')
    case('review: equality, object, method-group casts, interpolation, .Player',
         'void R(WorldSession who, object o) { ReferenceEquals(who, o); who.Equals(o); Register("x", (Action<WorldSession, string>)Who.Run); log.Info($"{who}"); }\n'
         'private static readonly object sync = new();\n',
         'void R(Player who, object o) { ReferenceEquals(who, o); who.Equals(o); Register("x", (Action<Player, string>)Who.Run); log.Info($"{who}"); }\n'
         'private static readonly object sync = new();\n',
         review=['ReferenceEquals', 'Equals:', 'object:', 'method group cast', 'interpolation'])
    case('quiet: a lock object or a field named Player is not listed',
         'private static readonly object sync = new();\nvoid Q(WorldSession s) { lock (sync) Use(swing.Player); }\n',
         'private static readonly object sync = new();\nvoid Q(Player s) { lock (sync) Use(swing.Player); }\n')
    case('multi-line block comments and verbatim strings are not swept',
         '/* WorldSession\n   WorldSession */ var s = @"line\nWorldSession"; WorldSession w;\n',
         '/* WorldSession\n   WorldSession */ var s = @"line\nWorldSession"; Player w;\n')

    passed = failed = 0
    for name, src, want, path, review in cases:
        got, res = sweep_text(src, path, tables)
        again, res2 = sweep_text(got, path, tables)
        problems = []
        if got != want:
            problems.append('output differs:\n--- want\n%s--- got\n%s' % (want, got))
        if again != got or res2.counts['type'] or res2.counts['twin'] or res2.counts['rename'] or res2.counts['static']:
            problems.append('a second run changes the output again:\n%s' % again)
        for word in review or []:
            if not any(word in why for _, why, _ in res.review):
                problems.append('review list misses %r: %r' % (word, res.review))
        if not review and res.review and name.startswith(('types', 'comments', 'interpolation', 'twin calls', 'the owner',
                                                          'an overload', 'bridge', 'words', 'multi-line', 'a namespace', 'quiet', 'a comment')):
            problems.append('unexpected review items: %r' % res.review)
        if problems:
            failed += 1
            print('FAIL %s\n  %s' % (name, '\n  '.join(problems)))
        else:
            passed += 1

    # Byte handling: BOM and CRLF survive a write.
    import tempfile
    d = tempfile.mkdtemp(prefix='player_sweep_')
    try:
        p = os.path.join(d, 'x.cs')
        with open(p, 'wb') as f:
            f.write(b'\xef\xbb\xbfWorldSession a;\r\nWorldSession b;\r\n')
        global REPO
        old_repo, REPO = REPO, d
        try:
            text, bom, crlf = read_file('x.cs')
            new, _ = sweep_text(text, 'x.cs', tables)
            write_file('x.cs', new, bom, crlf)
        finally:
            REPO = old_repo
        ok = open(p, 'rb').read() == b'\xef\xbb\xbfPlayer a;\r\nPlayer b;\r\n'
        passed, failed = (passed + 1, failed) if ok else (passed, failed + 1)
        if not ok:
            print('FAIL BOM / CRLF kept: %r' % open(p, 'rb').read())
    finally:
        for f in os.listdir(d):
            os.remove(os.path.join(d, f))
        os.rmdir(d)

    # The committed tables load and name only what exists.
    t = Tables.load()
    ok = all(form in ('twin', 'final') for _, _, _, form in t.twins) and t.statics and t.player_members
    passed, failed = (passed + 1, failed) if ok else (passed, failed + 1)
    if not ok:
        print('FAIL the committed tables (tools/refactor/player_sweep.txt, player_facade.txt) do not load')

    print('player_sweep self-test: %d passed, %d failed' % (passed, failed))
    return 1 if failed else 0


if __name__ == '__main__':
    sys.exit(main())

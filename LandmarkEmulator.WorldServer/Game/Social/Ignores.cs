namespace LandmarkEmulator.WorldServer.Game.Social
{
    /// <summary>
    /// Ignore lists (the client's Blocked list: BlockedWidget, player right-click Ignore / Stop ignoring, Lua
    /// Ui.IgnorePlayer / IgnorePlayerByGuid / StopIgnoringPlayerByGuid). Decoded 2026-10-12 (captured from the client,
    /// re/test/scenarios/adhoc/ignoreprobe.json); the layouts are the packet models (LandmarkEmulator.Protocol, rewrite
    /// step W0.7):
    /// <list type="bullet">
    /// <item>C→S IgnoreRequest, Command 0x1E sub 0x20 (<see cref="CommandIgnoreRequest"/>): a guid (0 when ignoring by
    /// name) and the name, ignore or stop; Network/Handlers/Social/CommandHandler.Social.cs hands it to the social service,
    /// which in process is <see cref="Request"/>.</item>
    /// <item>S→C IgnoreBase 0x72: <see cref="IgnoreList"/> (sub 1, on entry), <see cref="IgnoreAdd"/> (2),
    /// <see cref="IgnoreRemove"/> (3). The client keeps the list (it also feeds the requirement
    /// ClientRequirementIsOnIgnoreList) and prints IgnoreAdded / IgnoreRemoved.</item>
    /// </list>
    /// The server also enforces it: chat from an ignored player doesn't reach the ignoring player, and their trade,
    /// group and guild invitations are refused.
    /// Part of the social service: callers outside it use <see cref="Social.SocialServices"/> (LocalSocialService runs
    /// this code; social-service.md §6 step 1).
    /// </summary>
    public static partial class Ignores
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();
        private const int MaxIgnored = 100;

        private static readonly object sync = new();
        /// <summary>Per online player: ignored character id → name.</summary>
        private static readonly Dictionary<ulong, Dictionary<ulong, string>> lists = new();

        /// <summary>World entry: load the list and send it.</summary>
        public static void Enter(Player session)
        {
            Dictionary<ulong, string> list;
            using (var context = Db.Characters.NewContext())
                list = context.CharacterIgnore.Where(i => i.CharacterId == session.PlayerGuid)
                    .ToDictionary(i => i.IgnoredId, i => i.Name);
            lock (sync)
                lists[session.PlayerGuid] = list;
            session.Send(new IgnoreList
            {
                Entries = list.Select(e => new IgnoreListEntry { Guid = e.Key, Name = e.Value ?? "" }).ToList(),
            });
        }

        public static void Leave(Player session)
        {
            lock (sync)
                lists.Remove(session.PlayerGuid);
        }

        /// <summary>
        /// IgnoreListSync from the shared social service (Social/RemoteSocialService, social-service.md §5.4): replaces
        /// this zone's copy of a character's list, which <see cref="Ignoring"/> / <see cref="Refuses"/> read for
        /// everything the zone delivers itself. With the service remote the list lives there and this table is only
        /// the zone-side cache; requests to change it go to the service.
        /// </summary>
        public static void Replace(ulong character, IEnumerable<(ulong Guid, string Name)> list)
        {
            var copy = new Dictionary<ulong, string>();
            foreach ((ulong guid, string name) in list)
                copy[guid] = name ?? "";
            lock (sync)
                lists[character] = copy;
        }

        /// <summary>Does <paramref name="listener"/> ignore <paramref name="speaker"/>?</summary>
        public static bool Ignoring(Player listener, Player speaker)
        {
            if (listener == null || speaker == null)
                return false;
            lock (sync)
                return lists.TryGetValue(listener.PlayerGuid, out var list) && list.ContainsKey(speaker.PlayerGuid);
        }

        /// <summary>
        /// Does the character <paramref name="listener"/> (online here) have <paramref name="other"/> on their ignore list?
        /// By guid, for targets that need not be on this world (the guild roster's Ignore / Stop Ignoring buttons).
        /// </summary>
        public static bool IsIgnoring(ulong listener, ulong other)
        {
            lock (sync)
                return lists.TryGetValue(listener, out var list) && list.ContainsKey(other);
        }

        /// <summary>
        /// For invitations: true (and the inviter is told) when the invited player ignores the inviter.
        /// </summary>
        public static bool Refuses(Player target, Player inviter)
        {
            if (!Ignoring(target, inviter))
                return false;
            Chat.System(inviter, $"{target.CharacterName} is not accepting invitations from you.");
            log.Info($"{target.CharacterName} ignores {inviter.CharacterName}: invitation refused.");
            return true;
        }

        /// <summary>
        /// IgnoreRequest (Command 0x1E sub 0x20, in process): <paramref name="player"/> ignores (<paramref name="add"/>) or
        /// stops ignoring the character <paramref name="guid"/>, or, with guid 0, the one named
        /// <paramref name="first"/> <paramref name="last"/> (each part trimmed, joined by a space when there is a last
        /// part). Answered with <see cref="IgnoreAdd"/> / <see cref="IgnoreRemove"/>, a system line when refused, nothing
        /// when nothing changes. A body that does not read never gets here: the dispatcher drops it with a warning.
        /// </summary>
        public static void Request(Player player, ulong guid, string first, string last, bool add)
        {
            string name = (first ?? "").Trim();
            last = (last ?? "").Trim();
            if (last.Length > 0)
                name = (name + " " + last).Trim();

            var database = Db.Characters;
            CharacterModel target = guid != 0 ? database.GetCharacterById(guid).GetAwaiter().GetResult()
                : name.Length > 0 ? database.FindCharacterByName(name) : null;
            if (target?.DeleteTime != null)
                target = null;
            if (target == null)
            {
                Chat.System(player, $"There is no player named {name}.");
                return;
            }
            ulong me = player.PlayerGuid, other = target.Id;
            Dictionary<ulong, string> list;
            lock (sync)
            {
                if (!lists.TryGetValue(me, out list))
                    lists[me] = list = new Dictionary<ulong, string>();
            }

            if (add)
            {
                if (other == me)
                {
                    Chat.System(player, "You can't ignore yourself.");
                    return;
                }
                lock (sync)
                {
                    if (list.ContainsKey(other))
                        return;
                    if (list.Count >= MaxIgnored)
                    {
                        Chat.System(player, "Your ignore list is full.");
                        return;
                    }
                    list[other] = target.Name;
                }
                string ignoredName = target.Name;
                database.Save(c => c.CharacterIgnore.Add(new CharacterIgnoreModel { CharacterId = me, IgnoredId = other, Name = ignoredName }));
                player.Send(new IgnoreAdd { Guid = other, Name = ignoredName });
                log.Info($"{player.CharacterName} ignores {target.Name}.");
            }
            else
            {
                lock (sync)
                {
                    if (!list.Remove(other))
                        return;
                }
                database.Save(c => c.CharacterIgnore.Remove(new CharacterIgnoreModel { CharacterId = me, IgnoredId = other }));
                player.Send(new IgnoreRemove { Guid = other });
                log.Info($"{player.CharacterName} stopped ignoring {target.Name}.");
            }
        }
    }
}

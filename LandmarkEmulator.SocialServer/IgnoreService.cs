namespace LandmarkEmulator.SocialServer
{
    /// <summary>
    /// Ignore lists (the client's Blocked list), moved out of the world server's Game/Social/Ignores.cs with the same client
    /// behaviour (social-service.md §5.1 item 2):
    /// <list type="bullet">
    /// <item>IgnoreRequest (Command 0x1E/0x20, the model <see cref="CommandIgnoreRequest"/>: a guid (0 = by name), the
    /// name, ignore / stop; Ui.IgnorePlayer… FUN_14351fcc0 / FUN_143520cd0 / Block FUN_143521d80 / Unblock FUN_143513270),
    /// as the bytes the client sent, read with the same model the world reads (rewrite step W0.7).</item>
    /// <item>Answers <see cref="IgnoreAdd"/> (0x72/2) / <see cref="IgnoreRemove"/> (0x72/3); <see cref="IgnoreList"/>
    /// (0x72/1) on world entry. The client keeps the list (it also feeds ClientRequirementIsOnIgnoreList) and prints
    /// IgnoreAdded / IgnoreRemoved itself. Limit 100 (ours).</item>
    /// <item>The zone enforces it for what it delivers itself (chat by range, emotes, trade / group / guild invitations,
    /// mail) from IgnoreListSync, pushed on entry and after every change (§5.4).</item>
    /// </list>
    /// </summary>
    public sealed class IgnoreService
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        public const int MaxIgnored = 100;

        private readonly SocialHub hub;

        public IgnoreService(SocialHub hub) => this.hub = hub;

        /// <summary>Each character's ignored guids, read once and kept up to date: chat checks them per recipient and line.</summary>
        private readonly Dictionary<ulong, HashSet<ulong>> cache = new();

        /// <summary>Does <paramref name="listener"/> ignore <paramref name="speaker"/>?</summary>
        public bool Ignoring(ulong listener, ulong speaker)
        {
            if (!cache.TryGetValue(listener, out HashSet<ulong> ignored))
                cache[listener] = ignored = hub.Store.GetIgnores(listener).Keys.ToHashSet();
            return ignored.Contains(speaker);
        }

        /// <summary>World entry: the list to the client (0x72/1) and to its zone (IgnoreListSync).</summary>
        public void SendList(OnlineCharacter character)
        {
            IReadOnlyDictionary<ulong, string> list = hub.Store.GetIgnores(character.Guid);
            hub.SendTo(character, new IgnoreList
            {
                Entries = list.Select(e => new IgnoreListEntry { Guid = e.Key, Name = e.Value ?? "" }).ToList(),
            });
            Sync(character, list);
        }

        private void Sync(OnlineCharacter character, IReadOnlyDictionary<ulong, string> list)
        {
            if (character is not { Connected: true })
                return;
            hub.SendService(character.World, new IgnoreListSync
            {
                CharacterGuid = character.Guid,
                Ignored = list.Select(kv => (kv.Key, kv.Value ?? "")).ToList()
            });
        }

        /// <summary>IgnoreRequest, handed on by the zone.</summary>
        public void Handle(WorldLink world, ClientRequestForward request)
        {
            OnlineCharacter player = hub.Presence.FindConnected(world, request.CharacterGuid, request.ConnectionId);
            if (player == null)
            {
                log.Warn($"IgnoreRequest for {request.CharacterGuid:X} on {world} without a current connection: dropped.");
                return;
            }
            if (!ZoneMessage.TryRead(request.Body, out CommandIgnoreRequest ignore))
            {
                log.Warn($"Unreadable ignore request from {player}: {BitConverter.ToString(request.Body)}");
                return;
            }
            ulong guid = ignore.Guid;
            string name = (ignore.Name.First ?? "").Trim();
            string last = (ignore.Name.Last ?? "").Trim();
            if (last.Length > 0)
                name = (name + " " + last).Trim();
            bool add = ignore.Ignore != 0;

            SocialCharacterModel target = guid != 0 ? hub.Store.GetCharacter(guid)
                : name.Length > 0 ? hub.Store.FindCharacterByName(name) : null;
            if (target?.DeletedAt != null)
                target = null;
            if (target == null)
            {
                hub.SendTo(player, ClientPackets.SystemLine($"There is no player named {name}."));
                return;
            }

            IReadOnlyDictionary<ulong, string> list = hub.Store.GetIgnores(player.Guid);
            if (add)
            {
                if (target.Guid == player.Guid)
                {
                    hub.SendTo(player, ClientPackets.SystemLine("You can't ignore yourself."));
                    return;
                }
                if (list.ContainsKey(target.Guid))
                    return;
                if (list.Count >= MaxIgnored)
                {
                    hub.SendTo(player, ClientPackets.SystemLine("Your ignore list is full."));
                    return;
                }
                hub.Store.AddIgnore(player.Guid, target.Guid, target.Name);
                hub.SendTo(player, new IgnoreAdd { Guid = target.Guid, Name = target.Name ?? "" });
                log.Info($"{player} ignores {target.Name}.");
            }
            else
            {
                if (!hub.Store.RemoveIgnore(player.Guid, target.Guid))
                    return;
                hub.SendTo(player, new IgnoreRemove { Guid = target.Guid });
                log.Info($"{player} stopped ignoring {target.Name}.");
            }
            IReadOnlyDictionary<ulong, string> now = hub.Store.GetIgnores(player.Guid);
            cache[player.Guid] = now.Keys.ToHashSet();
            Sync(player, now);
        }
    }
}

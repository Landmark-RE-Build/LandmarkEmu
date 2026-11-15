namespace LandmarkEmulator.WorldServer.Game.Social
{
    /// <summary>
    /// Player chat (ChatBase 0x13 sub 1, the <see cref="PacketChat"/> model; client writer FUN_1432a93e0): kind, channel,
    /// from and to guids and names, the message, then trailing fields the server passes through unchanged.
    /// The server fills in the real sender (never trusting the client's) and relays: channel 0 (say) to players
    /// within <see cref="SayRange"/>, everything else to everyone online. Say / shout / emote / party are the zone's;
    /// the other channels go through the social service (<see cref="Social.ISocialService.RouteChat"/>).
    /// </summary>
    public static class Chat
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Wire channel ids = ChatChannels.txt row - 1: 0 Say, 1 Tell, 2 TellEcho, 3 Shout, 4 Emote, 5 Guild, 6 Officers,
        /// 7 System, 8 Party, 9 Public, 10 PlayerPublic (chat rooms), 11 Error, 12 Loot, 13 Combat. The client's chat
        /// commands (FUN_1432ac6b0) send Say, Tell, Shout (/shout /yell), Emote (/emote /em /me), Guild, Officers (/officer),
        /// Party (/party /p /groupsay) and the public / room channels; TellEcho, System, Error, Loot and Combat are lines
        /// only the server or the client itself makes, so a client sending them is dropped.
        /// </summary>
        public const ushort Say = 0, Tell = 1, Shout = 3, Emote = 4, Party = 8, Public = 9;
        private static readonly HashSet<ushort> ServerOnlyChannels = new() { 2, SystemChannelId, 11, 12, 13 };

        /// <summary>
        /// The client's trailing block after the message (writer FUN_1433562c0, reader FUN_143356a90; same in 0.589
        /// FUN_1432a93e0): vec4 position (+0x460), u64 (+0x478), u32 (+0x484), u32 (+0x480), u32 (+0x470), u8 (+0x238),
        /// u8 (+0x488) — 38 bytes — then, on channel 9 only, a u16 public channel id (+0x20) and, on channel 10 only, the
        /// room name string (+0x28).
        /// </summary>
        public const int TrailingFixedLength = PacketChat.TrailingFixedLength;

        /// <summary>
        /// The public channels (wire channel 9, ChatChannels.txt row 10 "Public"): a line names its channel by the u16
        /// after the fixed trailing block, and the client turns it into a name with FUN_143b67f50, which knows exactly one:
        /// 0 = "General" (any other id gives no name). The client registers General itself at every login (chat processor
        /// setup FUN_143367e40 → FUN_14335e8e0(9, 0, "General"): numbered slot 1, so "/1" talks in it; the default tab
        /// shows channel 9, and a separate "General" tab follows the ChatGeneralChannelSeperateTabEnabled setting) — the
        /// server sends nothing to "add" it.
        /// </summary>
        public const ushort GeneralChannelId = 0;
        public const string GeneralChannelName = "General";

        /// <summary>
        /// PacketChat kinds (the first u16 after the sub, client FUN_1432b7bc0 case 1): 0 a message; 2 "User '[target]' not
        /// found." (UI.ChatPacketInvalidTarget), 3 "User '[target]' is offline." (Chat.WhisperTargetOffline) — both
        /// about the second name block (+0x188).
        /// </summary>
        private const ushort KindMessage = PacketChat.KindMessage, KindTargetNotFound = PacketChat.KindTargetNotFound,
            KindTargetOffline = PacketChat.KindTargetOffline;
        private const float SayRange = 100f;
        /// <summary>
        /// /shout and /yell: a message to the zone, within a limited range (2016 wiki, Commands List). The
        /// client has no range constant for it; the server uses a wide radius in the sender's zone.
        /// </summary>
        private const float ShoutRange = 500f;
        private const int MaxMessageLength = 512;

        /// <summary>
        /// A chat message from a client (0x13 sub 1). The sender fields the client wrote are ignored and replaced with the
        /// real sender, then the message goes to its audience: say and emotes within 100 m, shouts within 500 m of the
        /// zone, party (8) to the group, guild (5) to the guild, officers (6) to ranks with JoinOfficerChat, rooms (10) to
        /// the room, other channels to everyone. Over-long or empty messages, server-only channels and muted guild
        /// members' guild lines are dropped.
        /// The zone keeps the range-based channels (say, shout, emote) and party; every other channel is handed to the
        /// social service (<see cref="Social.ISocialService.RouteChat"/>, the PacketChat forward of social-service.md
        /// §5.4), which runs <see cref="Route"/> while it is local.
        /// </summary>
        public static void Handle(Player player, PacketChat line)
        {
            Player sender = player;
            // Flood guard: a burst of 5 lines, then one every 1.5 s.
            if (!sender.ChatLimiter.TryTake())
            {
                if (sender.ChatWarnLimiter.TryTake())
                    System(sender, "You are sending messages too quickly.");
                return;
            }
            try
            {
                ushort kind = line.Kind;
                ushort channel = line.Channel;
                ulong to = line.ToGuid;
                string toName = line.ToName.First;
                // Typed rich-text tokens would become markup in every reader's chat window (L54): made harmless.
                string message = Shared.Game.RichTextTokens.Neutralize(line.Message);
                byte[] rest = line.Trailing;
                if (string.IsNullOrWhiteSpace(message) || message.Length > MaxMessageLength)
                    return;
                if (ServerOnlyChannels.Contains(channel))
                {
                    log.Debug($"{sender.CharacterName} sent chat on server-only channel {channel}: dropped.");
                    return;
                }
                // A public line must name a channel the clients can show: only General (0) has a name (FUN_143b67f50).
                if (channel == Public && PublicChannelOf(rest) != GeneralChannelId)
                {
                    log.Debug($"{sender.CharacterName} sent chat on unknown public channel {PublicChannelOf(rest)}: dropped.");
                    return;
                }
                // Party lines reach the group on every world through the social service while groups live there and
                // it is reachable (B.9, social-service.md §10); otherwise the zone keeps them to the members it hosts.
                if (!ZoneChannels.Contains(channel)
                    || (channel == Party && Social.SocialServices.Groups is { IsConnected: true }))
                {
                    Social.SocialServices.Service.RouteChat(sender, new Social.ChatLine(kind, channel, to, toName, message, rest));
                    return;
                }
                log.Info($"[chat {channel}] {sender.CharacterName}: {message}");

                ZonePacket relay = Build(kind, channel, sender, to, message, rest);
                IEnumerable<Player> recipients = channel == Party ? Groups.MembersOf(sender) : PlayerManager.Snapshot();
                // Say and emotes are heard nearby, shouts across a wide radius of the zone, party by the whole group.
                float range = channel == Say || channel == Emote ? SayRange : channel == Shout ? ShoutRange : float.MaxValue;
                foreach (Player session in recipients)
                    if (Social.SocialServices.IgnoreCache.Ignoring(session, sender))
                        continue;
                    else if (range == float.MaxValue || (session.ZoneId == sender.ZoneId
                            && Vector3.Distance(session.Position, sender.Position) <= range))
                        session.Send(relay);
            }
            catch (Exception e)
            {
                log.Debug($"Unreadable chat from {sender.CharacterName}: {e.Message} {BitConverter.ToString(line.Source.ToArray())}");
            }
        }

        /// <summary>Channels the zone delivers itself (by range, or to the party); the rest go to the social service.</summary>
        private static readonly HashSet<ushort> ZoneChannels = new() { Say, Shout, Emote, Party };

        /// <summary>
        /// The social side of a chat line (<see cref="Social.LocalSocialService.RouteChat"/>): tells to the named player,
        /// guild (5) to the guild, officers (6) to ranks with JoinOfficerChat, rooms (10) to the room, General (public 9)
        /// to the online players who have not left it (<see cref="PublicChannels"/>), other channels to everyone online;
        /// muted guild members' guild lines are dropped and the receivers' ignore lists apply.
        /// </summary>
        internal static void Route(Player sender, Social.ChatLine line)
        {
            ushort channel = line.Channel;
            if (channel == Tell)
            {
                SendTell(sender, line.Kind, line.To, line.ToName, line.Message, line.Rest);
                return;
            }
            Social.IGuildCache guilds = Social.SocialServices.GuildCache;
            if ((channel == Guilds.ChatChannel || channel == Guilds.OfficerChatChannel) && guilds.IsMuted(sender, channel))
            {
                System(sender, $"You are muted in {(channel == Guilds.ChatChannel ? "guild" : "officer")} chat.");
                return;
            }
            if (channel == Public && !PublicChannels.IsMember(sender))
            {
                // Someone who left General talks in it only after joining again [I] (no client text for this case).
                log.Debug($"{sender.CharacterName} spoke in {GeneralChannelName} after leaving it: dropped.");
                return;
            }
            log.Info($"[chat {channel}] {sender.CharacterName}: {line.Message}");

            ZonePacket relay = Build(line.Kind, channel, sender, line.To, line.Message, line.Rest);
            IEnumerable<Player> recipients = channel == Guilds.ChatChannel ? guilds.MembersOf(sender)
                : channel == Guilds.OfficerChatChannel ? guilds.OfficersOf(sender)
                : channel == ChatRooms.RoomChannel ? ChatRooms.MembersFor(sender, RoomNameOf(line.Rest))
                : channel == Public ? PlayerManager.Snapshot().Where(PublicChannels.IsMember)
                : PlayerManager.Snapshot();
            // These channels reach everyone they are for, wherever they are.
            foreach (Player session in recipients)
                if (!Ignores.Ignoring(session, sender))
                    session.Send(relay);
        }

        /// <summary>
        /// A creature speaks (a Story Node's text): a say line from the creature's guid and name to the players within
        /// <see cref="SayRange"/> of it.
        /// </summary>
        public static void NpcSay(ulong guid, string name, uint zone, Vector3 position, string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return;
            ZonePacket packet = ZonePacket.Of(PacketChat.Of(KindMessage, Say, guid, name, 0, "",
                message.Length > MaxMessageLength ? message[..MaxMessageLength] : message,
                ChatTrailer.ServerLine(position.X, position.Y, position.Z).ToBytes()));
            foreach (Player session in PlayerManager.InZone(zone))
                if (Vector3.Distance(session.Position, position) <= SayRange)
                    session.Send(packet);
            log.Info($"[npc say] {name}: {message}");
        }

        /// <summary>
        /// A chat line on the client's System channel (7, Chat.SystemFormat): the receiver hands it to the notification
        /// manager (FUN_1432b7bc0 case 7 → *DAT_145352490 (0.589; 0.695 DAT_145431a10) vtable +0x38) instead of a
        /// "says" line.
        /// </summary>
        public static void SystemChannel(Player player, string message)
        {
            player.Send(Build(KindMessage, SystemChannelId, null, player.PlayerGuid, message, ChatTrailer.ServerLine().ToBytes(), ""));
        }

        public const ushort SystemChannelId = 7;

        /// <summary>
        /// A system line to one player (e.g. why an action was refused) through the client's own system-message path
        /// (<see cref="SystemMessages"/>: PacketShowSystemMessage with client text 558682 "[*message*]"), so it shows like
        /// the client's own system lines. It used to be a Say line from "Server" ("[Server] says: ..."). Prefer
        /// <see cref="SystemMessages.Show"/> with the client's own text id wherever the client has one for the situation.
        /// </summary>
        public static void System(Player player, string message)
            => SystemMessages.Show(player, PlainMessageText, ("message", message));

        /// <summary>Client text 558682: just "[*message*]".</summary>
        public const uint PlainMessageText = 558682;

        /// <summary>
        /// A tell (/whisper, /tell; channel 1, the client's "Chat.WhisperFormat" "[X] whispers: …"): only the named player
        /// gets it (by guid when the client sent one, else by name), and the sender gets TellEcho (sub 5: {u64 target,
        /// name block, string message, bool}, "Chat.WhisperEchoFormat" "To [X]: …"). A name nobody online has answers
        /// kind 3 "is offline" when such a character exists, else kind 2 "not found". A tell to someone who ignores the
        /// sender is dropped as if delivered (the echo still shows), so ignoring stays invisible.
        /// </summary>
        private static void SendTell(Player sender, ushort kind, ulong to, string toName, string message, byte[] rest)
        {
            string name = (toName ?? "").Trim();
            Player target = (to != 0 ? PlayerManager.FindByGuid(to) : null)
                ?? PlayerManager.Snapshot().FirstOrDefault(s => !s.Disconnected
                    && string.Equals(s.CharacterName, name, StringComparison.OrdinalIgnoreCase));
            if (target == null || target.Disconnected)
            {
                bool exists = name.Length > 0 && Db.Characters.FindCharacterByName(name) != null;
                sender.Send(Build(exists ? KindTargetOffline : KindTargetNotFound, Tell, sender, 0, "", rest, name));
                log.Info($"[tell] {sender.CharacterName} -> {name}: {(exists ? "offline" : "not found")}.");
                return;
            }
            if (!Ignores.Ignoring(target, sender))
                target.Send(Build(KindMessage, Tell, sender, target.PlayerGuid, message, rest, target.CharacterName));
            sender.Send(new TellEcho { TargetGuid = target.PlayerGuid, TargetName = PacketChat.NameOf(target.CharacterName), Message = message });
            log.Info($"[tell] {sender.CharacterName} -> {target.CharacterName}: {message}");
        }

        /// <summary>
        /// A chat line (<see cref="PacketChat"/>): kind, channel, sender guid, target guid, sender name, the target's name
        /// (empty for channel messages), the message and the client's trailing fields (position etc.) passed through. One
        /// packet for every recipient.
        /// </summary>
        private static ZonePacket Build(ushort kind, ushort channel, Player sender, ulong to, string message, byte[] rest,
            string toName = "")
            => ZonePacket.Of(PacketChat.Of(kind, channel, sender?.PlayerGuid ?? 0ul, sender?.CharacterName ?? "Server", to, toName,
                message, rest));

        /// <summary>The room a channel-10 message is for (<see cref="PacketChat.RoomNameOf"/>); null when unreadable.</summary>
        private static string RoomNameOf(byte[] rest) => PacketChat.RoomNameOf(rest);

        /// <summary>
        /// The public channel a channel-9 message is for (<see cref="PacketChat.PublicChannelOf"/>); <see cref="ushort.MaxValue"/>
        /// when missing.
        /// </summary>
        public static ushort PublicChannelOf(byte[] rest) => PacketChat.PublicChannelOf(rest);
    }
}

// Guilds.Requests.cs: part of the partial class Guilds (main file: Guilds.cs).
//
// The GuildBase requests: one entry point per client request, taking the player and the model the dispatcher read
// (Protocol/Zone/Messages/Guild/; Network/Handlers/Social/GuildHandler through the social service seam), and the byte
// entry the dev command "guildpacket" still uses.

namespace LandmarkEmulator.WorldServer.Game.Social
{
    public static partial class Guilds
    {
        /// <summary>GuildCreate (sub 1): found a guild.</summary>
        public static void Create(Player player, GuildCreate request)
            => Run(player, GuildSub.Create, request.Source, s => Create(s, request.Name?.Trim() ?? ""));

        /// <summary>GuildDisbandRequest (sub 2).</summary>
        public static void Disband(Player player, GuildDisbandRequest request)
            => Run(player, GuildSub.Disband, request.Source, Disband);

        /// <summary>GuildInvite (sub 4): by guid or by name (<see cref="GuildInvites"/>); a body that does not read is logged.</summary>
        public static void Invite(Player player, GuildInvite request) => Run(player, GuildSub.Invite, request.Source, s =>
        {
            if (request.Truncated)
                log.Debug($"Unreadable guild invite from {s.CharacterName}: {BitConverter.ToString(request.Source.ToArray())}");
            else
                Invite(s, new GuildInvites.Request(request.GuildId, request.TargetGuid, request.Name.Trim()));
        });

        /// <summary>GuildInviteReply (sub 5): accept or decline the player's open invitation.</summary>
        public static void ReplyToInvite(Player player, GuildInviteReply request) => Run(player, GuildSub.InviteReply, request.Source, s =>
        {
            log.Debug($"Guild invite reply from {s.CharacterName}: {BitConverter.ToString(request.Source.ToArray())}");
            Reply(s, request.Accept);
        });

        /// <summary>GuildInviteRevoke (sub 6).</summary>
        public static void RevokeInvite(Player player, GuildInviteRevoke request)
            => Run(player, GuildSub.InviteRevoke, request.Source, s => Revoke(s, request.InvitationId));

        /// <summary>GuildChangeMemberRankRequest (sub 0xA): promote, demote or hand on the leadership.</summary>
        public static void ChangeMemberRank(Player player, GuildChangeMemberRankRequest request)
            => Run(player, GuildSub.ChangeMemberRank, request.Source, s => ChangeRank(s, request));

        /// <summary>GuildMotdUpdateRequest (sub 0xB).</summary>
        public static void UpdateMotd(Player player, GuildMotdUpdateRequest request)
            // Shown in members' chat windows: typed rich-text tokens made harmless (L54).
            => Run(player, GuildSub.MotdUpdate, request.Source, s => SetMotd(s, Shared.Game.RichTextTokens.Neutralize(request.Motd ?? "")));

        /// <summary>GuildKick (sub 0xC): by guid or by name (<see cref="GuildKicks"/>); a body that does not read is logged.</summary>
        public static void Kick(Player player, GuildKick request) => Run(player, GuildSub.Kick, request.Source, s =>
        {
            if (request.Truncated)
                log.Debug($"Unreadable guild kick from {s.CharacterName}: {BitConverter.ToString(request.Source.ToArray())}");
            else
                Kick(s, new GuildKicks.Request(request.GuildId, request.TargetGuid, request.Name.Trim()));
        });

        /// <summary>GuildQuit (sub 0xD).</summary>
        public static void Quit(Player player, GuildQuit request)
            => Run(player, GuildSub.Quit, request.Source, s => Remove(s.PlayerGuid, s.CharacterName));

        /// <summary>GuildUpdateRankRequest (sub 0xE): a rank edited in the guild window.</summary>
        public static void EditRank(Player player, GuildUpdateRankRequest request)
            => Run(player, GuildSub.UpdateRank, request.Source, s => UpdateRank(s, request));

        /// <summary>GuildDescriptionUpdate (sub 0xF).</summary>
        public static void UpdateDescription(Player player, GuildDescriptionUpdate request)
            => Run(player, GuildSub.DescriptionUpdate, request.Source, s => SetDescription(s, request));

        /// <summary>GuildRequestMutePlayer (sub 0x10).</summary>
        public static void MuteMember(Player player, GuildRequestMutePlayer request)
            => Run(player, GuildSub.RequestMutePlayer, request.Source, s => Mute(s, request));

        /// <summary>GuildUpdateAppDataField (sub 0x11).</summary>
        public static void UpdateAppData(Player player, GuildUpdateAppDataField request)
            => Run(player, GuildSub.UpdateAppDataField, request.Source, s => SetAppData(s, request));

        /// <summary>Every other GuildBase sub: counted and logged (the old switch's default).</summary>
        public static void Unanswered(Player player, SubMessage message)
        {
            Player session = player;
            lock (sync)
                EnsureLoaded();
            Network.OpcodeStats.Unanswered("Guilds 0x83", (ushort)message.Sub);
            log.Debug($"Guild packet 0x{message.Sub:X2} from {session.CharacterName}: {BitConverter.ToString(message.Body.ToArray())}");
        }

        /// <summary>
        /// One request, as the old switch ran it: the guilds are loaded first (outside the catch), then an exception is
        /// logged at debug level and the request has no effect.
        /// </summary>
        private static void Run(Player player, uint sub, ReadOnlyMemory<byte> body, Action<Player> request)
        {
            Player session = player;
            lock (sync)
                EnsureLoaded();
            try
            {
                request(session);
            }
            catch (Exception e)
            {
                log.Debug($"Unreadable guild packet 0x{sub:X2} from {session.CharacterName}: {e.Message} {BitConverter.ToString(body.ToArray())}");
            }
        }

        /// <summary>
        /// A GuildBase request that arrived without the dispatcher, as a <see cref="SubMessage"/> (u16 sub, the body after
        /// it): the dev command "guildpacket" (DevCommands, through <see cref="ISocialService.Guild(Player, SubMessage)"/>).
        /// Read with the sub's model and run as the client's request; a body the model does not read is
        /// logged as the old switch logged it.
        /// </summary>
        public static void Handle(Player session, SubMessage message)
        {
            lock (sync)
                EnsureLoaded();
            Player player = session;
            ushort sub = (ushort)message.Sub;
            byte[] body = message.Body.ToArray();
            try
            {
                switch (sub)
                {
                    case (ushort)GuildSub.Create: Create(player, ReadModel<GuildCreate>(body)); break;
                    case (ushort)GuildSub.Disband: Disband(player, ReadModel<GuildDisbandRequest>(body)); break;
                    case (ushort)GuildSub.Invite: Invite(player, ReadModel<GuildInvite>(body)); break;
                    case (ushort)GuildSub.InviteReply: ReplyToInvite(player, ReadModel<GuildInviteReply>(body)); break;
                    case (ushort)GuildSub.InviteRevoke: RevokeInvite(player, ReadModel<GuildInviteRevoke>(body)); break;
                    case (ushort)GuildSub.ChangeMemberRank: ChangeMemberRank(player, ReadModel<GuildChangeMemberRankRequest>(body)); break;
                    case (ushort)GuildSub.MotdUpdate: UpdateMotd(player, ReadModel<GuildMotdUpdateRequest>(body)); break;
                    case (ushort)GuildSub.Kick: Kick(player, ReadModel<GuildKick>(body)); break;
                    case (ushort)GuildSub.Quit: Quit(player, ReadModel<GuildQuit>(body)); break;
                    case (ushort)GuildSub.UpdateRank: EditRank(player, ReadModel<GuildUpdateRankRequest>(body)); break;
                    case (ushort)GuildSub.DescriptionUpdate: UpdateDescription(player, ReadModel<GuildDescriptionUpdate>(body)); break;
                    case (ushort)GuildSub.RequestMutePlayer: MuteMember(player, ReadModel<GuildRequestMutePlayer>(body)); break;
                    case (ushort)GuildSub.UpdateAppDataField: UpdateAppData(player, ReadModel<GuildUpdateAppDataField>(body)); break;
                    default: Unanswered(player, message); break;
                }
            }
            catch (Exception e)
            {
                log.Debug($"Unreadable guild packet 0x{sub:X2} from {session.CharacterName}: {e.Message} {BitConverter.ToString(body)}");
            }
        }

        private static T ReadModel<T>(byte[] body) where T : ZoneMessage, new()
        {
            var model = new T { Source = body };
            model.Read(new GamePacketReader(body));
            return model;
        }
    }
}

// GuildService.Requests.cs: part of the partial class GuildService (main file: GuildService.cs).
//
// The GuildBase request router: a request the zone handed on (ClientRequestForward), read by its u16 sub with the same
// model the world's dispatcher reads (Protocol/Zone/Messages/Guild/) and passed to the method for it.

namespace LandmarkEmulator.SocialServer
{
    public sealed partial class GuildService
    {
        // ---- Requests ---------------------------------------------------------------------------------------------------

        /// <summary>A GuildBase request handed on by the zone.</summary>
        public void Handle(WorldLink world, ClientRequestForward request)
        {
            OnlineCharacter player = hub.Presence.FindConnected(world, request.CharacterGuid, request.ConnectionId);
            if (player == null)
            {
                log.Warn($"Guild request 0x{request.Sub:X2} for {request.CharacterGuid:X} on {world} without a current connection: dropped.");
                return;
            }
            byte[] body = request.Body;
            try
            {
                switch (request.Sub)
                {
                    case GuildSub.Create:
                        Create(player, Read<GuildCreate>(body).Name?.Trim() ?? "");
                        break;
                    case GuildSub.Invite:
                        GuildInvite invite = Read<GuildInvite>(body);
                        if (!invite.Truncated)
                            Invite(player, new GuildInvites.Request(invite.GuildId, invite.TargetGuid, invite.Name.Trim()));
                        else
                            log.Debug($"Unreadable guild invite from {player}: {BitConverter.ToString(body)}");
                        break;
                    case GuildSub.InviteReply:
                        Reply(player, Read<GuildInviteReply>(body).Accept);
                        break;
                    case GuildSub.InviteRevoke:
                        Revoke(player, Read<GuildInviteRevoke>(body).InvitationId);
                        break;
                    case GuildSub.MotdUpdate:
                        // Shown in members' chat windows: typed rich-text tokens made harmless (L54).
                        SetMotd(player, LandmarkEmulator.Shared.Game.RichTextTokens.Neutralize(Read<GuildMotdUpdateRequest>(body).Motd ?? ""));
                        break;
                    case GuildSub.Quit:
                        Read<GuildQuit>(body);
                        Remove(player.Guid, player.Name);
                        break;
                    case GuildSub.Kick:
                        GuildKick kick = Read<GuildKick>(body);
                        if (!kick.Truncated)
                            Kick(player, new GuildKicks.Request(kick.GuildId, kick.TargetGuid, kick.Name.Trim()));
                        else
                            log.Debug($"Unreadable guild kick from {player}: {BitConverter.ToString(body)}");
                        break;
                    case GuildSub.ChangeMemberRank:
                        ChangeRank(player, Read<GuildChangeMemberRankRequest>(body));
                        break;
                    case GuildSub.Disband:
                        Read<GuildDisbandRequest>(body);
                        Disband(player);
                        break;
                    case GuildSub.UpdateRank:
                        UpdateRank(player, Read<GuildUpdateRankRequest>(body));
                        break;
                    case GuildSub.DescriptionUpdate:
                        SetDescription(player, Read<GuildDescriptionUpdate>(body));
                        break;
                    case GuildSub.UpdateAppDataField:
                        SetAppData(player, Read<GuildUpdateAppDataField>(body));
                        break;
                    case GuildSub.RequestMutePlayer:
                        Mute(player, Read<GuildRequestMutePlayer>(body));
                        break;
                    default:
                        log.Debug($"Guild packet 0x{request.Sub:X2} from {player}: {BitConverter.ToString(body)}");
                        break;
                }
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                log.Debug($"Unreadable guild packet 0x{request.Sub:X2} from {player}: {e.Message} {BitConverter.ToString(body)}");
            }
        }

        /// <summary>
        /// The request's model, read as the world's dispatcher reads it (inside the router's try, so a body that does not
        /// read is logged as before).
        /// </summary>
        private static T Read<T>(byte[] body) where T : ZoneMessage, new()
        {
            var model = new T { Source = body };
            model.Read(new GamePacketReader(body));
            return model;
        }
    }
}

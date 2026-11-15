// GuildHandler.cs: the Guild 0x83 handlers; split out of InteractionHandler in rewrite step H3a (docs/refactor-plan.md
// "Handlers"), the family's handler class with its packet models since rewrite Phase 4, lane L1b (docs/packets/recipe.md).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// GuildBase 0x83 (u16 sub): guilds (see <see cref="Game.Social.Guilds"/>), through the social service seam
    /// (<see cref="Game.Social.SocialServices"/>: the world's own guilds, or the request handed on whole to the social
    /// service, which answers the client).
    /// </summary>
    [ZoneFamily(ZoneBase.Guild)]
    public static class GuildHandler
    {
        /// <summary>GuildCreate (sub 1).</summary>
        [ZoneMessageHandler]
        public static void Create(WorldSession session, GuildCreate request)
            => Game.Social.SocialServices.Service.CreateGuild(session.Player, request);

        /// <summary>GuildDisbandRequest (sub 2).</summary>
        [ZoneMessageHandler]
        public static void Disband(WorldSession session, GuildDisbandRequest request)
            => Game.Social.SocialServices.Service.DisbandGuild(session.Player, request);

        /// <summary>GuildInvite (sub 4).</summary>
        [ZoneMessageHandler]
        public static void Invite(WorldSession session, GuildInvite request)
            => Game.Social.SocialServices.Service.InviteToGuild(session.Player, request);

        /// <summary>GuildInviteReply (sub 5).</summary>
        [ZoneMessageHandler]
        public static void InviteReply(WorldSession session, GuildInviteReply request)
            => Game.Social.SocialServices.Service.ReplyToGuildInvite(session.Player, request);

        /// <summary>GuildInviteRevoke (sub 6).</summary>
        [ZoneMessageHandler]
        public static void InviteRevoke(WorldSession session, GuildInviteRevoke request)
            => Game.Social.SocialServices.Service.RevokeGuildInvite(session.Player, request);

        /// <summary>GuildChangeMemberRankRequest (sub 0xA).</summary>
        [ZoneMessageHandler]
        public static void ChangeMemberRank(WorldSession session, GuildChangeMemberRankRequest request)
            => Game.Social.SocialServices.Service.ChangeGuildMemberRank(session.Player, request);

        /// <summary>GuildMotdUpdateRequest (sub 0xB).</summary>
        [ZoneMessageHandler]
        public static void Motd(WorldSession session, GuildMotdUpdateRequest request)
            => Game.Social.SocialServices.Service.SetGuildMotd(session.Player, request);

        /// <summary>GuildKick (sub 0xC).</summary>
        [ZoneMessageHandler]
        public static void Kick(WorldSession session, GuildKick request)
            => Game.Social.SocialServices.Service.KickFromGuild(session.Player, request);

        /// <summary>GuildQuit (sub 0xD).</summary>
        [ZoneMessageHandler]
        public static void Quit(WorldSession session, GuildQuit request)
            => Game.Social.SocialServices.Service.QuitGuild(session.Player, request);

        /// <summary>GuildUpdateRankRequest (sub 0xE).</summary>
        [ZoneMessageHandler]
        public static void UpdateRank(WorldSession session, GuildUpdateRankRequest request)
            => Game.Social.SocialServices.Service.UpdateGuildRank(session.Player, request);

        /// <summary>GuildDescriptionUpdate (sub 0xF).</summary>
        [ZoneMessageHandler]
        public static void Description(WorldSession session, GuildDescriptionUpdate request)
            => Game.Social.SocialServices.Service.SetGuildDescription(session.Player, request);

        /// <summary>GuildRequestMutePlayer (sub 0x10).</summary>
        [ZoneMessageHandler]
        public static void Mute(WorldSession session, GuildRequestMutePlayer request)
            => Game.Social.SocialServices.Service.MuteGuildMember(session.Player, request);

        /// <summary>GuildUpdateAppDataField (sub 0x11).</summary>
        [ZoneMessageHandler]
        public static void AppData(WorldSession session, GuildUpdateAppDataField request)
            => Game.Social.SocialServices.Service.SetGuildAppData(session.Player, request);

        /// <summary>Every other GuildBase sub: counted and logged (the old switch's default).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Game.Social.SocialServices.Service.GuildUnanswered(session.Player, message);
    }
}

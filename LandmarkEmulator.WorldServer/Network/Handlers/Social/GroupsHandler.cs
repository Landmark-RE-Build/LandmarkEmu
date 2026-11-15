// GroupsHandler.cs: the Groups 0x2B handlers; split out of InteractionHandler in rewrite step H3a, the family's handler
// class with its packet models since rewrite Phase 4, lane L1a (docs/refactor-plan.md "Handlers",
// docs/packets/recipe.md).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// GroupsBase 0x2B (u8 sub): groups (see <see cref="Game.Social.Groups"/>). Every sub the server reads is bound by its
    /// model; a sub without one goes to <see cref="Game.Social.Groups.Unanswered"/> (the family's fallback).
    /// </summary>
    [ZoneFamily(ZoneBase.Groups)]
    public static class GroupsHandler
    {
        /// <summary>GroupInviteRequest (0x2B sub 1): "/invite Name" or the right-click menu's invite.</summary>
        [ZoneMessageHandler]
        public static void Invite(WorldSession session, GroupInviteRequest request) => Game.Social.Groups.Invite(session.Player, request);

        /// <summary>GroupJoinRequest (0x2B sub 2): the invite popup's Accept / Decline.</summary>
        [ZoneMessageHandler]
        public static void Join(WorldSession session, GroupJoinRequest request) => Game.Social.Groups.Join(session.Player, request);

        /// <summary>GroupAutoGroupRequest (0x2B sub 3): "/party autoparty".</summary>
        [ZoneMessageHandler]
        public static void AutoGroup(WorldSession session, GroupAutoGroupRequest request) => Game.Social.Groups.AutoGroup(session.Player, request);

        /// <summary>GroupLeave (0x2B sub 4): the party window's Leave, "/party leave".</summary>
        [ZoneMessageHandler]
        public static void Leave(WorldSession session, GroupLeave request) => Game.Social.Groups.Leave(session.Player, request);

        /// <summary>GroupKick (0x2B sub 5): "/party kick Name", the party frame's Kick.</summary>
        [ZoneMessageHandler]
        public static void Kick(WorldSession session, GroupKick request) => Game.Social.Groups.Kick(session.Player, request);

        /// <summary>GroupDisband (0x2B sub 6): "/party disband".</summary>
        [ZoneMessageHandler]
        public static void Disband(WorldSession session, GroupDisband request) => Game.Social.Groups.Disband(session.Player, request);

        /// <summary>GroupSetGroupFlagsRequest (0x2B sub 7): "/party partyautoon|off, lfmon|off, lfmoptions".</summary>
        [ZoneMessageHandler]
        public static void SetFlags(WorldSession session, GroupSetGroupFlagsRequest request) => Game.Social.Groups.SetFlags(session.Player, request);

        /// <summary>GroupSetGroupOwnerRequest (0x2B sub 8): "/party promote Name", the party frame's Promote.</summary>
        [ZoneMessageHandler]
        public static void SetOwner(WorldSession session, GroupSetGroupOwnerRequest request) => Game.Social.Groups.SetOwner(session.Player, request);

        /// <summary>GroupSetGroupDescriptionRequest (0x2B sub 9): "/party lfmoptions".</summary>
        [ZoneMessageHandler]
        public static void SetDescription(WorldSession session, GroupSetGroupDescriptionRequest request) => Game.Social.Groups.SetDescription(session.Player, request);

        /// <summary>GroupFindLookingForMoreGroup (0x2B sub 0xD): "/party lfmsearch".</summary>
        [ZoneMessageHandler]
        public static void FindLookingForMore(WorldSession session, GroupFindLookingForMoreGroup request) => Game.Social.Groups.FindLookingForMore(session.Player, request);

        /// <summary>GroupGetGroupInfoRequest (0x2B sub 0xE): "/party getpartyinfo N".</summary>
        [ZoneMessageHandler]
        public static void GetGroupInfo(WorldSession session, GroupGetGroupInfoRequest request) => Game.Social.Groups.GetGroupInfo(session.Player, request);

        /// <summary>GroupJoinLookingForMoreRequest (0x2B sub 0x10): "/party lfmjoin N".</summary>
        [ZoneMessageHandler]
        public static void JoinLookingForMore(WorldSession session, GroupJoinLookingForMoreRequest request) => Game.Social.Groups.JoinLookingForMore(session.Player, request);

        /// <summary>GroupAcceptTeleport (0x2B sub 0x26): the cavern trip dialog's Yes.</summary>
        [ZoneMessageHandler]
        public static void AcceptTeleport(WorldSession session, GroupAcceptTeleport request) => Game.Social.Groups.AcceptTeleport(session.Player, request);

        /// <summary>Every other GroupsBase sub: the server has no answer for it (counted and logged).</summary>
        [ZoneSubFallback]
        public static void Other(WorldSession session, SubMessage message)
            => Game.Social.Groups.Unanswered(session.Player, message);
    }
}

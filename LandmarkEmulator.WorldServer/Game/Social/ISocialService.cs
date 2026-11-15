namespace LandmarkEmulator.WorldServer.Game.Social
{
    /// <summary>
    /// The shared social service as the zone (this world server) sees it: friends, ignore lists, guilds, the chat
    /// channels that are not range-based (tells, guild, officer, public, rooms), chat rooms and mail
    /// (trace/architecture/social-service.md §5.1). Live ran these in one service shared by every world: friends, guild
    /// and ignore requests on the client's World channel, chat lines and all mail requests on the Zone channel and
    /// handed on by the zone (channels-589.tsv, architecture-leads.md L7 / L8).
    /// <para>
    /// Today <see cref="LocalSocialService"/> runs the existing code (Friends, Ignores, Guilds, Chat, ChatRooms, Mail)
    /// in this process; a later RemoteSocialService forwards the same calls to the `social` container
    /// (social-service.md §6 steps 2-3). Every method maps to one message of the spec's §5.3 / §5.4 so the remote
    /// version needs no new seam: requests carry the player's session (the remote version takes its connection id and
    /// zone-verified character guid from it) and the client body unchanged; answers go to the client from the service.
    /// </para>
    /// The zone's own read-only questions (does X ignore Y, which guild is X in, who lists X as a friend, where is X)
    /// are the caches in <see cref="SocialServices"/> (<see cref="IIgnoreCache"/>, <see cref="IGuildCache"/>,
    /// <see cref="IFriendOfCache"/>, <see cref="IPresenceLookup"/>), fed by IgnoreListSync / SocialStateForZone /
    /// PresenceQuery once the service is remote.
    /// </summary>
    public interface ISocialService
    {
        /// <summary>
        /// The player entered the world (the gateway's CharacterEnteredWorld event, spec §5.3 / §5.5): their friends list
        /// (FriendBase 0x4D sub 1), ignore list (IgnoreBase 0x72 sub 1), guild data + ranks (GuildBase 0x83 subs 0x13 /
        /// 0x0E) and a pending guild invitation; online notes to the friends and guildmates who see them.
        /// </summary>
        void PlayerEntered(Player session);

        /// <summary>
        /// The player left the world (CharacterLeftWorld): out of every chat room (RoomInfoNotification kind 5 to the
        /// others), offline notes to friends (FriendBase sub 3) and guildmates (GuildBase 0x18), ignore list dropped.
        /// </summary>
        void PlayerLeft(Player session);

        /// <summary>
        /// The player is on another landscape now (the spec's ZoneChanged, §5.4: presence location for guild LastZone and
        /// friend status). Nothing to do while the service is local.
        /// </summary>
        void PlayerChangedZone(Player session);

        /// <summary>
        /// A character was deleted (TASKS 6.42, <see cref="CharacterDeletion"/>): it leaves every friends list and its
        /// guild (P4624, P5311). Local: done here; remote: the service is told (CharacterDirectoryUpdate Deleted) and does
        /// it. <paramref name="name"/> is the name it had. False when it could not be done now (service unreachable):
        /// the caller tries again later. Idempotent.
        /// </summary>
        bool CharacterDeleted(ulong characterGuid, ulong accountId, string name);

        /// <summary>
        /// AddFriendRequest (Command 0x1E sub 0x10, <see cref="CommandAddFriendRequest"/>), as the dispatcher read it: in
        /// process the typed values go to <see cref="Friends.HandleAdd"/>, remote the bytes the client sent.
        /// </summary>
        void AddFriend(Player player, CommandAddFriendRequest request);

        /// <summary>ConfirmFriendResponse (Command 0x1E sub 0x14, <see cref="CommandConfirmFriendResponse"/>): the answer to a request.</summary>
        void ConfirmFriend(Player player, CommandConfirmFriendResponse response);

        /// <summary>RemoveFriendRequest (Command 0x1E sub 0x12, <see cref="CommandRemoveFriendRequest"/>: by name or, from the player menu, by guid).</summary>
        void RemoveFriend(Player player, CommandRemoveFriendRequest request);

        /// <summary>
        /// Admin /friend forceadd | remove (Command 0x1E sub 0x4CF / 0x4D0, <see cref="CommandForceFriendRequest"/>; the rules
        /// in LandmarkEmulator.Internal.Social.AdminFriends). The caller has checked the admin flag. Done where the friends
        /// lists live (in-process, or the social service), the same changes and client packets as a normal add / remove;
        /// the outcome is logged and told to the admin (<see cref="AdminCommands.ReportFriendResult"/>) — by the remote
        /// service when its answer arrives.
        /// </summary>
        void AdminFriend(Player admin, ushort commandSub, CommandForceFriendRequest request);

        /// <summary>
        /// IgnoreRequest (Command 0x1E sub 0x20, <see cref="CommandIgnoreRequest"/>), as the dispatcher read it: in process
        /// the typed values go to <see cref="Ignores.Request"/>, remote the bytes the client sent
        /// (<see cref="ZoneMessage.Source"/>) go to the service.
        /// </summary>
        void Ignore(Player player, CommandIgnoreRequest request);

        /// <summary>
        /// A GuildBase 0x83 request that arrived without the dispatcher (the dev command "guildpacket"), as a
        /// <see cref="SubMessage"/> (<see cref="SubMessage.Sub"/>, the body after it): read with the sub's model and run as
        /// the client's request (<see cref="Guilds.Handle(Player, SubMessage)"/>), or handed on whole to a remote service.
        /// </summary>
        void Guild(Player player, SubMessage message);

        // GuildBase 0x83 requests (the models in Protocol/Zone/Messages/Guild/; Network/Handlers/Social/GuildHandler).

        /// <summary>GuildCreate (sub 1).</summary>
        void CreateGuild(Player player, GuildCreate request);

        /// <summary>GuildDisbandRequest (sub 2).</summary>
        void DisbandGuild(Player player, GuildDisbandRequest request);

        /// <summary>GuildInvite (sub 4).</summary>
        void InviteToGuild(Player player, GuildInvite request);

        /// <summary>GuildInviteReply (sub 5).</summary>
        void ReplyToGuildInvite(Player player, GuildInviteReply request);

        /// <summary>GuildInviteRevoke (sub 6).</summary>
        void RevokeGuildInvite(Player player, GuildInviteRevoke request);

        /// <summary>GuildChangeMemberRankRequest (sub 0xA).</summary>
        void ChangeGuildMemberRank(Player player, GuildChangeMemberRankRequest request);

        /// <summary>GuildMotdUpdateRequest (sub 0xB).</summary>
        void SetGuildMotd(Player player, GuildMotdUpdateRequest request);

        /// <summary>GuildKick (sub 0xC).</summary>
        void KickFromGuild(Player player, GuildKick request);

        /// <summary>GuildQuit (sub 0xD).</summary>
        void QuitGuild(Player player, GuildQuit request);

        /// <summary>GuildUpdateRankRequest (sub 0xE).</summary>
        void UpdateGuildRank(Player player, GuildUpdateRankRequest request);

        /// <summary>GuildDescriptionUpdate (sub 0xF).</summary>
        void SetGuildDescription(Player player, GuildDescriptionUpdate request);

        /// <summary>GuildRequestMutePlayer (sub 0x10).</summary>
        void MuteGuildMember(Player player, GuildRequestMutePlayer request);

        /// <summary>GuildUpdateAppDataField (sub 0x11).</summary>
        void SetGuildAppData(Player player, GuildUpdateAppDataField request);

        /// <summary>Any other GuildBase sub.</summary>
        void GuildUnanswered(Player player, SubMessage message);

        // ChatBase 0x13 room requests (the models in Protocol/Zone/Messages/Chat/; Network/Handlers/Social/ChatHandler).

        /// <summary>PlayerPublicChatJoinRoomRequest (0x0A): /join.</summary>
        void ChatJoinRoom(Player player, PlayerPublicChatJoinRoomRequest request);

        /// <summary>PlayerPublicChatLeaveRoomRequest (0x0C): /leave.</summary>
        void ChatLeaveRoom(Player player, PlayerPublicChatLeaveRoomRequest request);

        /// <summary>
        /// Command 0x1E ChatChannelOn (0x22) / ChatChannelOff (0x23) (<see cref="CommandChatChannelRequest"/>): join or
        /// leave a public channel (General). No answer to the client (<see cref="PublicChannels"/>).
        /// </summary>
        void ChatChannel(Player player, CommandChatChannelRequest request);

        /// <summary>
        /// A chat line on a channel the service routes (the PacketChat forward, spec §5.4): tell (1), guild (5),
        /// officer (6), public (9), player rooms (10) and any other channel that isn't range-based. The zone has already
        /// read the line, applied the sender's flood limit and dropped server-only channels; say / shout / emote / party
        /// stay with the zone (<see cref="Chat.Handle"/>). The service fills in the real sender, applies guild mutes and
        /// the receivers' ignore lists, and delivers.
        /// </summary>
        void RouteChat(Player sender, ChatLine line);

        // MailBase 0xF8 requests (the models in Protocol/Zone/Messages/Mail/; Network/Handlers/Social/MailHandler).

        /// <summary>MailInboxListRequest (sub 7): the inbox.</summary>
        void MailInbox(Player player, MailInboxListRequest request);

        /// <summary>MailComposeRequest (sub 1): send a mail.</summary>
        void MailCompose(Player player, MailComposeRequest request);

        /// <summary>MailReadMsgRequest (sub 9): open a message.</summary>
        void MailRead(Player player, MailReadMsgRequest request);

        /// <summary>MailDeleteMsgRequest (sub 0xB).</summary>
        void MailDelete(Player player, MailDeleteMsgRequest request);

        /// <summary>MailConsumeAttachmentRequest (sub 0x10): take attachments.</summary>
        void MailTakeAttachments(Player player, MailConsumeAttachmentRequest request);

        /// <summary>MailAttachItemToComposeRequest (sub 0x15): may this stack go into the compose window?</summary>
        void MailAttach(Player player, MailAttachItemToComposeRequest request);

        /// <summary>Any other MailBase sub from the client (counted and logged).</summary>
        void MailUnanswered(Player player, SubMessage message);

        /// <summary>
        /// A MailBase request that arrived without the dispatcher (the dev command <c>mailpacket</c>), as a
        /// <see cref="SubMessage"/> (<see cref="SubMessage.Sub"/>, the body after it): read as the dispatcher reads it and
        /// handed to the typed methods above (<see cref="Social.Mail.Dispatch(ISocialService, Player, SubMessage)"/>).
        /// </summary>
        void Mail(Player player, SubMessage message);

        /// <summary>
        /// A mail from the game rather than a player (the spec's System mail, cMailPacketIdSystem 0xF8 / 0x16): coins
        /// (0 = none) and items attached; a kind (MailModel.Kind) makes the client write its own sender / subject / body
        /// for that kind. The recipient is told at once when online.
        /// </summary>
        void SendSystemMail(ulong recipient, string from, string subject, string body, uint coins,
            IEnumerable<(uint Item, uint Count)> items = null, uint kind = 0);

        /// <summary>Does the character have a letter still holding an item of this definition (it counts as owned)?</summary>
        bool HasMailAttachment(ulong recipient, uint itemDefinition);

        /// <summary>
        /// Which of these item definitions the character has on a letter still holding it — <see cref="HasMailAttachment"/>
        /// for several at once (the Founder's Chest, review 2026-10-18b #5). Blocking (a database read, or the social
        /// service's answers): call it off the world thread. A definition that can't be checked counts as held.
        /// </summary>
        HashSet<uint> MailAttachmentKinds(ulong recipient, IReadOnlyCollection<uint> itemDefinitions);
    }

    /// <summary>
    /// A PacketChat line as the zone read it (ChatBase 0x13 sub 1, client writer FUN_1432a93e0 / 0.695 FUN_1433562c0):
    /// kind, channel, the target's guid and first name (tells), the message, and the client's trailing block (vec4
    /// position, u64, u32 × 3, u8 × 2, then the u16 public channel id on channel 9 or the room name on channel 10;
    /// <see cref="Chat.TrailingFixedLength"/>) passed through unchanged. The client's own sender fields are
    /// not kept: the service always uses the real sender.
    /// </summary>
    public sealed record ChatLine(ushort Kind, ushort Channel, ulong To, string ToName, string Message, byte[] Rest);
}

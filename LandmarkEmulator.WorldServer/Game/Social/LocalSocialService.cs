namespace LandmarkEmulator.WorldServer.Game.Social
{
    /// <summary>
    /// The social service inside this world server: today's code (<see cref="Friends"/>, <see cref="Ignores"/>,
    /// <see cref="Guilds"/>, the routed part of <see cref="Chat"/>, <see cref="ChatRooms"/>, <see cref="Mail"/>) behind
    /// <see cref="ISocialService"/> and the zone caches, unchanged. Data stays in the shared `lmemu_character` tables and
    /// "who is online" is this process's <see cref="PlayerManager"/>, so nothing social crosses worlds yet
    /// (social-service.md §4); the remote service (§6 steps 2-5) changes that without touching the callers.
    /// </summary>
    public sealed class LocalSocialService : ISocialService, IIgnoreCache, IGuildCache, IFriendOfCache, IPresenceLookup
    {
        public void PlayerEntered(Player session)
        {
            Friends.Enter(session);
            Ignores.Enter(session);
            Guilds.Enter(session);
        }

        public void PlayerLeft(Player session)
        {
            ChatRooms.Forget(session);
            PublicChannels.Forget(session);
            Friends.Leave(session);
            Ignores.Leave(session);
            Guilds.Leave(session);
        }

        public void PlayerChangedZone(Player session)
        {
        }

        public bool CharacterDeleted(ulong characterGuid, ulong accountId, string name)
        {
            Friends.CharacterDeleted(characterGuid);
            Guilds.CharacterDeleted(characterGuid, name);
            return true;
        }

        public void AddFriend(Player player, CommandAddFriendRequest request) => Friends.HandleAdd(player, request.Name, request.Guid);
        public void ConfirmFriend(Player player, CommandConfirmFriendResponse response) => Friends.HandleResponse(player, response);
        public void RemoveFriend(Player player, CommandRemoveFriendRequest request)
            => Friends.HandleRemove(player, FriendRemoveRequest.Of(request.Name.First, request.Name.Last, request.Guid));
        public void AdminFriend(Player admin, ushort commandSub, CommandForceFriendRequest request)
            => Friends.HandleAdminForce(admin, commandSub, Friends.AdminRequest(request));
        public void Ignore(Player player, CommandIgnoreRequest request)
            => Ignores.Request(player, request.Guid, request.Name.First, request.Name.Last, request.Ignore != 0);
        public void Guild(Player player, SubMessage message) => Guilds.Handle(player, message);
        public void CreateGuild(Player player, GuildCreate request) => Guilds.Create(player, request);
        public void DisbandGuild(Player player, GuildDisbandRequest request) => Guilds.Disband(player, request);
        public void InviteToGuild(Player player, GuildInvite request) => Guilds.Invite(player, request);
        public void ReplyToGuildInvite(Player player, GuildInviteReply request) => Guilds.ReplyToInvite(player, request);
        public void RevokeGuildInvite(Player player, GuildInviteRevoke request) => Guilds.RevokeInvite(player, request);
        public void ChangeGuildMemberRank(Player player, GuildChangeMemberRankRequest request) => Guilds.ChangeMemberRank(player, request);
        public void SetGuildMotd(Player player, GuildMotdUpdateRequest request) => Guilds.UpdateMotd(player, request);
        public void KickFromGuild(Player player, GuildKick request) => Guilds.Kick(player, request);
        public void QuitGuild(Player player, GuildQuit request) => Guilds.Quit(player, request);
        public void UpdateGuildRank(Player player, GuildUpdateRankRequest request) => Guilds.EditRank(player, request);
        public void SetGuildDescription(Player player, GuildDescriptionUpdate request) => Guilds.UpdateDescription(player, request);
        public void MuteGuildMember(Player player, GuildRequestMutePlayer request) => Guilds.MuteMember(player, request);
        public void SetGuildAppData(Player player, GuildUpdateAppDataField request) => Guilds.UpdateAppData(player, request);
        public void GuildUnanswered(Player player, SubMessage message) => Guilds.Unanswered(player, message);
        public void ChatJoinRoom(Player player, PlayerPublicChatJoinRoomRequest request) => ChatRooms.JoinRoom(player, request);
        public void ChatLeaveRoom(Player player, PlayerPublicChatLeaveRoomRequest request) => ChatRooms.LeaveRoom(player, request);
        public void ChatChannel(Player player, CommandChatChannelRequest request) => PublicChannels.Handle(player, request.On, request.Channel);
        public void RouteChat(Player sender, ChatLine line) => Chat.Route(sender, line);
        public void MailInbox(Player player, MailInboxListRequest request) => Game.Social.Mail.Inbox(player, request);
        public void MailCompose(Player player, MailComposeRequest request) => Game.Social.Mail.Compose(player, request);
        public void MailRead(Player player, MailReadMsgRequest request) => Game.Social.Mail.Read(player, request);
        public void MailDelete(Player player, MailDeleteMsgRequest request) => Game.Social.Mail.Delete(player, request);
        public void MailTakeAttachments(Player player, MailConsumeAttachmentRequest request) => Game.Social.Mail.TakeAttachments(player, request);
        public void MailAttach(Player player, MailAttachItemToComposeRequest request) => Game.Social.Mail.Attach(player, request);
        public void MailUnanswered(Player player, SubMessage message) => Game.Social.Mail.Unanswered(player, message);
        public void Mail(Player player, SubMessage message) => Game.Social.Mail.Dispatch(this, player, message);

        public void SendSystemMail(ulong recipient, string from, string subject, string body, uint coins,
            IEnumerable<(uint Item, uint Count)> items = null, uint kind = 0)
            => Game.Social.Mail.SendSystemMail(recipient, from, subject, body, coins, items, kind);

        public bool HasMailAttachment(ulong recipient, uint itemDefinition) => Game.Social.Mail.HasAttachment(recipient, itemDefinition);

        public HashSet<uint> MailAttachmentKinds(ulong recipient, IReadOnlyCollection<uint> itemDefinitions)
            => Game.Social.Mail.AttachmentKinds(recipient, itemDefinitions);

        // Zone caches: answered straight from the service's own state.

        public bool Ignoring(Player listener, Player speaker) => Ignores.Ignoring(listener, speaker);
        public bool Refuses(Player target, Player inviter) => Ignores.Refuses(target, inviter);

        public ulong GuildIdOf(ulong character) => Guilds.GuildIdOf(character);
        public ulong GuildIdByName(string name) => Guilds.GuildIdByName(name);
        public string GuildName(ulong guildId) => Guilds.GuildName(guildId);
        public List<Player> MembersOf(Player session) => Guilds.MembersOf(session);
        public List<Player> OfficersOf(Player session) => Guilds.OfficersOf(session);
        public bool IsMuted(Player session, ushort channel) => Guilds.IsMuted(session, channel);

        public IReadOnlyCollection<ulong> FriendOf(ulong character)
            => Db.Characters.GetFriendOf(character);

        public SocialPresence Find(ulong character)
            => PlayerManager.FindByGuid(character) is Player s
                ? new SocialPresence(s.PlayerGuid, s.CharacterName, WorldConfig.Current.ZoneServerId, s.ZoneId)
                : null;
    }
}

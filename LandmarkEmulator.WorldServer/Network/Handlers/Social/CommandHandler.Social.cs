// CommandHandler.Social.cs: part of the partial class CommandHandler (main file: Core/CommandHandler.cs).
//
// The Command 0x1E subs of the social module, one handler method per message, bound by the model's type (rewrite step
// W0.7: IgnoreRequest is the pilot; the friends, chat channel, chat bubble and /random subs since Phase 5, lane L13;
// docs/packets/recipe.md). In the Social folder since the pre-Phase-4 fixups (moved unchanged from Core/).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    public static partial class CommandHandler
    {
        /// <summary>
        /// IgnoreRequest (Command 0x1E sub 0x20, <see cref="CommandIgnoreRequest"/>): ignore or stop ignoring a player,
        /// done where the ignore lists live (the social service, in this process or remote).
        /// </summary>
        [ZoneMessageHandler]
        public static void Ignore(WorldSession session, CommandIgnoreRequest request)
            => Game.Social.SocialServices.Service.Ignore(session.Player, request);

        /// <summary>AddFriendRequest (Command 0x1E sub 0x10, <see cref="CommandAddFriendRequest"/>): done where the friends lists live.</summary>
        [ZoneMessageHandler]
        public static void AddFriend(WorldSession session, CommandAddFriendRequest request)
            => Game.Social.SocialServices.Service.AddFriend(session.Player, request);

        /// <summary>RemoveFriendRequest (Command 0x1E sub 0x12, <see cref="CommandRemoveFriendRequest"/>).</summary>
        [ZoneMessageHandler]
        public static void RemoveFriend(WorldSession session, CommandRemoveFriendRequest request)
            => Game.Social.SocialServices.Service.RemoveFriend(session.Player, request);

        /// <summary>
        /// ConfirmFriendResponse (Command 0x1E sub 0x14, <see cref="CommandConfirmFriendResponse"/>): Accept / Refuse on the
        /// client's "Friend Invite" popup (Game/Social/Friends.cs).
        /// </summary>
        [ZoneMessageHandler]
        public static void ConfirmFriend(WorldSession session, CommandConfirmFriendResponse response)
            => Game.Social.SocialServices.Service.ConfirmFriend(session.Player, response);

        /// <summary>
        /// SetChatBubbleColor (Command 0x1E sub 0x15, <see cref="CommandSetChatBubbleColorRequest"/>; Lua
        /// Ui.SetChatColorFgBgSz): see Game.Social.ChatBubbleColor. The guid the client wrote is ignored: the sender is the
        /// session.
        /// </summary>
        [ZoneMessageHandler]
        public static void SetChatBubbleColor(WorldSession session, CommandSetChatBubbleColorRequest request)
            => Game.Social.ChatBubbleColor.Set(session.Player, request.Foreground, request.Background, request.Size);

        /// <summary>FriendsPositionRequest (Command 0x1E sub 0x18, the map): friends' positions, FriendBase sub 5.</summary>
        [ZoneMessageHandler]
        public static void FriendsPosition(WorldSession session, CommandFriendsPositionRequest request)
            => Game.Social.FriendPositions.Handle(session.Player);

        /// <summary>ChatChannelOn (Command 0x1E sub 0x22, <see cref="CommandChatChannelOn"/>; Lua Ui.ChannelOn): join General.</summary>
        [ZoneMessageHandler]
        public static void ChatChannelOn(WorldSession session, CommandChatChannelOn request)
            => Game.Social.SocialServices.Service.ChatChannel(session.Player, request);

        /// <summary>ChatChannelOff (Command 0x1E sub 0x23, <see cref="CommandChatChannelOff"/>; Lua Ui.ChannelOff): leave General.</summary>
        [ZoneMessageHandler]
        public static void ChatChannelOff(WorldSession session, CommandChatChannelOff request)
            => Game.Social.SocialServices.Service.ChatChannel(session.Player, request);

        /// <summary>/random (Command 0x1E sub 0x5B, <see cref="CommandRandomRequest"/>): the server rolls; see Game.Social.RandomRoll.</summary>
        [ZoneMessageHandler]
        public static void Random(WorldSession session, CommandRandomRequest request)
            => Game.Social.RandomRoll.Handle(session.Player, request.Start, request.End);
    }
}

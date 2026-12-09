using LandmarkEmulator.WorldServer.Network.Message;
using LandmarkEmulator.WorldServer.Network.Message.Model;
using NLog;

using LandmarkEmulator.Shared.Logging;
namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// Chat (0x13). Sub 1 is a chat message; <see cref="Game.Chat"/> fills in the real sender and relays it by channel.
    /// </summary>
    public static class ChatHandler
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// Passes chat messages (sub 1) to <see cref="Game.Chat.Handle"/> and room requests to the social service; other
        /// subs are only logged.
        /// </summary>
        [ZoneMessageHandler(ZoneMessageOpcode.ChatBase)]
        public static void HandleChat(WorldSession session, ChatRequest request)
        {
            if (request.SubOpcode == 1)
                Game.Chat.Handle(session, request.Body);
            else if (request.SubOpcode == Game.ChatRooms.JoinRequest || request.SubOpcode == Game.ChatRooms.LeaveRequest)
                Game.Social.SocialServices.Service.ChatRoom(session, (ushort)request.SubOpcode, request.Body);
            else
            {
                Network.OpcodeStats.Unanswered("Chat 0x13", request.SubOpcode);
                DebugCategories.Debug(log, DebugCat.Misc, () => $"Unhandled chat request {request.SubOpcode}.");
            }
        }
    }
}

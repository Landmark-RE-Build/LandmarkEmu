// Command 0x1E sub 0x22 (C→S): ChatChannelOn (rewrite Phase 5, lane L13; the layout is CommandChatChannelRequest's).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>CommandPacketChatChannelOn, Command 0x1E sub 0x22, C→S: join a public channel (see <see cref="CommandChatChannelRequest"/>).</summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ChatChannelOn, Direction.ToServer)]
    public sealed class CommandChatChannelOn : CommandChatChannelRequest
    {
        public override bool On => true;
    }
}

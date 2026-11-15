// Command 0x1E sub 0x23 (C→S): ChatChannelOff (rewrite Phase 5, lane L13; the layout is CommandChatChannelRequest's).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>CommandPacketChatChannelOff, Command 0x1E sub 0x23, C→S: leave a public channel (see <see cref="CommandChatChannelRequest"/>).</summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ChatChannelOff, Direction.ToServer)]
    public sealed class CommandChatChannelOff : CommandChatChannelRequest
    {
        public override bool On => false;
    }
}

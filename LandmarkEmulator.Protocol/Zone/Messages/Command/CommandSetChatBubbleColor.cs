// Command 0x1E sub 0x15 (S→C): a character's chat bubble colours (rewrite Phase 5, lane L13; the layout
// Game/Social/ChatBubbleColor.cs built by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketSetChatBubbleColor, Command 0x1E sub 0x15, S→C (the Command dispatcher FUN_1433baf00 case 0x15 →
    /// FUN_1433bbef0 reads it with FUN_1433833e0; FUN_142d5d290 writes the values into the entity with that guid) [P].
    /// Layout: <c>{u32 foreground, u32 background, u32 size, u64 guid}</c>, the request's
    /// (<see cref="CommandSetChatBubbleColorRequest"/>). Characters loaded later get the colours in LightweightToFullPc
    /// (2nd-4th u32 of the character blob). Where the client draws them is an open lead (agent-chat.md).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.SetChatBubbleColor, Direction.ToClient)]
    public sealed class CommandSetChatBubbleColor : ZoneMessage
    {
        public uint Foreground { get; set; }
        public uint Background { get; set; }
        public uint Size { get; set; }
        public ulong Guid { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Foreground = reader.ReadU32();
            Background = reader.ReadU32();
            Size = reader.ReadU32();
            Guid = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Foreground);
            writer.WriteU32(Background);
            writer.WriteU32(Size);
            writer.WriteU64(Guid);
        }
    }
}

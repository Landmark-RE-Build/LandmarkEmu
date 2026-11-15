// Command 0x1E sub 0x15 (C→S): the player set chat bubble colours (rewrite Phase 5, lane L13; Game/Social/ChatBubbleColor.cs
// read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketSetChatBubbleColor, Command 0x1E sub 0x15, C→S (Zone channel; writer 0.695 FUN_142c13c00) [P]. Layout:
    /// <c>{u32 foreground, u32 background, u32 size, u64 guid, tail}</c>. Lua Ui.SetChatColorFgBgSz(fg, bg, size)
    /// FUN_1435d2a20 → FUN_142d4c740 sends it with the player's own guid (DAT_145430c58) and writes the three values
    /// straight into the local character entity (+0x219c fg, +0x21a0 bg, +0x21a4 size). No shipped script calls that
    /// native, so the unmodified 0.695 client never sends this today. <see cref="Guid"/> is never trusted: the colours are
    /// the sender's (Game/Social/ChatBubbleColor). Read strictly (a short body is dropped, as before); <see cref="Tail"/>:
    /// bytes the server never read. The server's copy to the other players is <see cref="CommandSetChatBubbleColor"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.SetChatBubbleColor, Direction.ToServer)]
    public sealed class CommandSetChatBubbleColorRequest : ZoneMessage
    {
        public uint Foreground { get; set; }
        public uint Background { get; set; }
        public uint Size { get; set; }
        public ulong Guid { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Foreground = reader.ReadU32();
            Background = reader.ReadU32();
            Size = reader.ReadU32();
            Guid = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Foreground);
            writer.WriteU32(Background);
            writer.WriteU32(Size);
            writer.WriteU64(Guid);
            writer.WriteBytes(Tail);
        }
    }
}

// Command 0x1E sub 0x49 (C→S): the client asks for one item definition (rewrite Phase 5, lane L13; the Command handler's switch read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketItemDefinitionRequest, Command 0x1E sub 0x49, C→S (0.695 FUN_14335a2e0, from its icon / tooltip wait
    /// lists when a definition is not cached or still pending) [P]. Layout: <c>{u32 item definition id, tail}</c>. Read
    /// strictly: a body without the id is dropped (the old read threw). Answered with <see cref="CommandItemDefinitionReply"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ItemDefinitionRequest, Direction.ToServer)]
    public sealed class CommandItemDefinitionRequest : ZoneMessage
    {
        public uint Id { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Id = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Id);
            writer.WriteBytes(Tail);
        }
    }
}

// Command 0x1E sub 0x09 (C→S): the player interacts with an entity (rewrite Phase 5, lane L13; the Command handler's switch read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketInteractRequest, Command 0x1E sub 0x09, C→S (sub ids per 0.695 FUN_14340fc20) [P]: the player used an
    /// entity (a crafting station's window, a chest, a vault prop; Game/Fixtures/Interactions.cs). Layout:
    /// <c>{u64 guid, tail}</c>. Read strictly: a body without the guid is dropped (the old read threw).
    /// <see cref="Tail"/>: bytes the server never read.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.InteractRequest, Direction.ToServer)]
    public sealed class CommandInteractRequest : ZoneMessage
    {
        public ulong Guid { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteBytes(Tail);
        }
    }
}

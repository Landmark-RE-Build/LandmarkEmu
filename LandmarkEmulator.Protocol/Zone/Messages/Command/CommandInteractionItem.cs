// Command 0x1E sub 0x4C (C→S): the player used an item through its interaction (rewrite Phase 5, lane L13; the Command handler's switch read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketInteractionItem, Command 0x1E sub 0x4C, C→S [P] (the id table has no name at 0x4C; the coverage table
    /// lists the sub): an item was used through its interaction, e.g. right-clicked in the inventory. Layout:
    /// <c>{u64 item guid, tail}</c>. Read strictly: a body without the guid is dropped (the old read threw). The Build Site
    /// Flag answers with <see cref="CommandInteractionClaim"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, 0x4C, Direction.ToServer)]
    public sealed class CommandInteractionItem : ZoneMessage
    {
        public ulong Item { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Item = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Item);
            writer.WriteBytes(Tail);
        }
    }
}

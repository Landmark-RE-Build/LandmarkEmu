// GroupsBase 0x2B sub 4 (C→S): leaving the party (rewrite Phase 4, lane L1a; the world's Game/Social/Groups.cs and the
// social service never read its body).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketLeave, 0x2B sub 4, C→S (the 0.695 and 0.589 clients' writers) [P]: the party
    /// window's Leave and "/party leave". The body (<c>{u32 1, u32 0}</c> as seen) was never read: it is kept whole as
    /// <see cref="Tail"/>, so any body reads, as before.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.Leave, Direction.ToServer)]
    public sealed class GroupLeave : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

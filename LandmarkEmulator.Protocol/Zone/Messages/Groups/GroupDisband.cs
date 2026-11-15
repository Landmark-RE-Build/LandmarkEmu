// GroupsBase 0x2B sub 6 (C→S): the leader ends the party (rewrite Phase 4, lane L1a; the world's Game/Social/Groups.cs
// and the social service never read its body).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketDisband, 0x2B sub 6, C→S (the 0.695 and 0.589 clients' writers) [P]: "/party
    /// disband". The body (<c>{u32 1, u32 0}</c> as seen) was never read: it is kept whole as <see cref="Tail"/>, so any
    /// body reads, as before.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.Disband, Direction.ToServer)]
    public sealed class GroupDisband : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

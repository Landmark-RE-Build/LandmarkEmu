// GroupsBase 0x2B sub 3 (C→S): the auto-party request (rewrite Phase 4, lane L1a; the world's Game/Social/Groups.cs
// never read its body).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketAutoGroup as the client sends it, 0x2B sub 3, C→S (the 0.695 and 0.589
    /// clients' writers) [P]: "/party autoparty" (Lua Groups.GroupAutoGroup). The body
    /// (<c>{u32 1, u32 0}</c> as seen) was never read: it is kept whole as <see cref="Tail"/>, so any body reads, as
    /// before. The world answers with <see cref="GroupAutoGroup"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.AutoGroup, Direction.ToServer)]
    public sealed class GroupAutoGroupRequest : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

// GroupsBase 0x2B sub 0xD (C→S): the party finder's search (rewrite Phase 4, lane L1a; the world's
// Game/Social/Groups.cs only logs it).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketFindLookingForMoreGroup, 0x2B sub 0xD, C→S (the 0.695 and 0.589 clients' writers)
    /// [P]: "/party lfmsearch". The server logs it and sends nothing (the client reads its reply,
    /// GroupPacketFindLookingForMoreGroupReply 0x18, and drops it: FUN_142deb9a0). The body was never read: it is kept
    /// whole as <see cref="Tail"/>, so any body reads, as before.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.FindLookingForMoreGroup, Direction.ToServer)]
    public sealed class GroupFindLookingForMoreGroup : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

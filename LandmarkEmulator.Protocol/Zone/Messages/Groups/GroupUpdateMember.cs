// GroupsBase 0x2B sub 0x13 (S→C): a member's party-frame row again (rewrite Phase 4, lane L1a; the layout the world and the social service wrote by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketUpdateMember, 0x2B sub 0x13, S→C (0.589 handler FUN_142d4fb50) [P]. Layout: <c>{u32,
    /// GroupMember member}</c>; the client finds the row by the member's guid and shows the bars, distance and zone
    /// again. <see cref="Unknown0"/> is sent as 0 (meaning open).
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.UpdateMember, Direction.ToClient)]
    public sealed class GroupUpdateMember : ZoneMessage
    {
        public uint Unknown0 { get; set; }
        public GroupMember Member { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Member = reader.ReadRecord<GroupMember>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteRecord(Member);
        }
    }
}

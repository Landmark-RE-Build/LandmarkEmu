// GroupsBase 0x2B sub 0x12 (S→C): a new member for the players already in the group (rewrite Phase 4, lane L1a; the
// layout the world and the social service wrote by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketAddMember, 0x2B sub 0x12, S→C (0.589 reader FUN_142d45590, and the 0.695 client's) [P]. Layout:
    /// <c>{u32, u32 group id, GroupMember member}</c>. <see cref="Unknown0"/> is sent as 0 (meaning open).
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.AddMember, Direction.ToClient)]
    public sealed class GroupAddMember : ZoneMessage
    {
        public uint Unknown0 { get; set; }
        public uint GroupId { get; set; }
        public GroupMember Member { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            GroupId = reader.ReadU32();
            Member = reader.ReadRecord<GroupMember>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(GroupId);
            writer.WriteRecord(Member);
        }
    }
}

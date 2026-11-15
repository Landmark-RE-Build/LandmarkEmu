// GroupsBase 0x2B sub 0x11 (S→C): the whole group, which opens the Party window (rewrite Phase 4, lane L1a; the layout
// the world and the social service wrote by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketAddGroup, 0x2B sub 0x11, S→C (0.589 reader FUN_142d4ca90) [P]. Layout: <c>{u32, group}</c>,
    /// the group (reader 0.589 FUN_142d3e830): <c>{u32 id, u64 leader, u8, u8, string, u32, u32 n ×
    /// GroupMemberEntry, u32, bool}</c>. Sent to a player who joined or formed a group (and again on a new connection
    /// with the social service). The fields between the leader and the members and the two after them are sent as
    /// defaults (<see cref="Unknown1"/> .. <see cref="Unknown6"/>); their meaning is open (OPEN-LEADS).
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.AddGroup, Direction.ToClient)]
    public sealed class GroupAddGroup : ZoneMessage
    {
        public uint Unknown0 { get; set; }
        public uint GroupId { get; set; }
        public ulong Leader { get; set; }
        public byte Unknown1 { get; set; }
        public byte Unknown2 { get; set; }
        public string Unknown3 { get; set; } = "";
        public uint Unknown4 { get; set; }
        public List<GroupMemberEntry> Members { get; set; } = new();
        public uint Unknown5 { get; set; }
        public bool Unknown6 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            GroupId = reader.ReadU32();
            Leader = reader.ReadU64();
            Unknown1 = reader.ReadU8();
            Unknown2 = reader.ReadU8();
            Unknown3 = reader.ReadStr();
            Unknown4 = reader.ReadU32();
            Members = reader.ReadRecords<GroupMemberEntry>(GroupMemberEntry.MinimumSize);
            Unknown5 = reader.ReadU32();
            Unknown6 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(GroupId);
            writer.WriteU64(Leader);
            writer.WriteU8(Unknown1);
            writer.WriteU8(Unknown2);
            writer.WriteStr(Unknown3);
            writer.WriteU32(Unknown4);
            writer.WriteRecords(Members);
            writer.WriteU32(Unknown5);
            writer.WriteBool(Unknown6);
        }
    }
}

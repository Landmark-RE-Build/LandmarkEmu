// GroupsBase 0x2B sub 0x15 (S→C): the group ends for this player (rewrite Phase 4, lane L1a; the layout the world and
// the social service wrote by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketRemoveGroup, 0x2B sub 0x15, S→C (0.589 handler FUN_142d4e890) [P]. Layout: <c>{u32, u32
    /// reason, u32 group id}</c>; reasons 0 success, 1 error, 2 invalid, 3 too small, 4 disbanded.
    /// <see cref="Unknown0"/> is sent as 0 (meaning open).
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.RemoveGroup, Direction.ToClient)]
    public sealed class GroupRemoveGroup : ZoneMessage
    {
        /// <summary>Reasons: 2 invalid (ours: the social service forgot the group), 3 too small (one member left),
        /// 4 disbanded.</summary>
        public const uint Invalid = 2, TooSmall = 3, Disbanded = 4;

        public uint Unknown0 { get; set; }
        public uint Reason { get; set; }
        public uint GroupId { get; set; }

        public static GroupRemoveGroup Of(uint groupId, uint reason) => new() { Reason = reason, GroupId = groupId };

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Reason = reader.ReadU32();
            GroupId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(Reason);
            writer.WriteU32(GroupId);
        }
    }
}

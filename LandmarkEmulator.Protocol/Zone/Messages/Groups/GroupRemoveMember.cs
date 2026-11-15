// GroupsBase 0x2B sub 0x16 (S→C): a member leaves the group (rewrite Phase 4, lane L1a; the layout the world and the
// social service wrote by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketRemoveMember, 0x2B sub 0x16, S→C (0.589 handler FUN_142d4edd0) [P]. Layout: <c>{u32, u32
    /// reason, u64 member}</c>, then <c>{u64 by, bool}</c> when the reason is <see cref="Kicked"/>; reasons 0 success,
    /// 1 error, 2 invalid, 3 left, 4 kicked, 5 faction changed, 6 swapped. The member themself gets it too (the client
    /// drops its whole group then). <see cref="Unknown0"/> and <see cref="Unknown1"/> are sent as 0 / false (meaning
    /// open).
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.RemoveMember, Direction.ToClient)]
    public sealed class GroupRemoveMember : ZoneMessage
    {
        /// <summary>Reasons: 3 left (or offline), 4 kicked.</summary>
        public const uint Left = 3, Kicked = 4;

        public uint Unknown0 { get; set; }
        public uint Reason { get; set; }
        public ulong Member { get; set; }
        /// <summary>Who kicked the member (only on the wire when <see cref="Reason"/> is <see cref="Kicked"/>).</summary>
        public ulong By { get; set; }
        /// <summary>After <see cref="By"/> (only on the wire when kicked).</summary>
        public bool Unknown1 { get; set; }

        public static GroupRemoveMember Of(ulong member, uint reason, ulong by = 0) => new() { Reason = reason, Member = member, By = by };

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Reason = reader.ReadU32();
            Member = reader.ReadU64();
            if (Reason == Kicked)
            {
                By = reader.ReadU64();
                Unknown1 = reader.ReadBool();
            }
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(Reason);
            writer.WriteU64(Member);
            if (Reason == Kicked)
            {
                writer.WriteU64(By);
                writer.WriteBool(Unknown1);
            }
        }
    }
}

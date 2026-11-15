// One member of AddGroup 0x11's member list (rewrite Phase 4, lane L1a; a record of the Groups family 0x2B only, so it
// lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A member of a whole group (<see cref="GroupAddGroup"/>; inside the group record, reader 0.589 FUN_142d3e830) [P]:
    /// <c>{u64 guid, GroupMember member}</c>, the guid the client keys the party frame's row by.
    /// </summary>
    public sealed class GroupMemberEntry : IZoneRecord
    {
        /// <summary>The smallest entry on the wire: the guid and a member record's player block.</summary>
        public const uint MinimumSize = 8 + GroupPlayer.MinimumSize;

        public ulong Guid { get; set; }
        public GroupMember Member { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Member = reader.ReadRecord<GroupMember>();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteRecord(Member);
        }
    }
}

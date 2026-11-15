// One bar of a group member's party-frame row (rewrite Phase 4, lane L1a; part of GroupMember, the Groups family 0x2B's
// member record).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>One bar of a member's party-frame row: <c>{u32 type, u32 current, u32 max}</c> [P].</summary>
    public sealed class GroupMemberResource : IZoneRecord
    {
        /// <summary>The entry's size on the wire.</summary>
        public const uint Size = 12;

        /// <summary>Resource types: 1 health, 2 energy / mana, 11 armor.</summary>
        public const uint Health = 1, Energy = 2, Armor = 11;

        public uint Type { get; set; }
        public uint Current { get; set; }
        public uint Max { get; set; }

        public void Read(GamePacketReader reader)
        {
            Type = reader.ReadU32();
            Current = reader.ReadU32();
            Max = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Type);
            writer.WriteU32(Current);
            writer.WriteU32(Max);
        }
    }
}

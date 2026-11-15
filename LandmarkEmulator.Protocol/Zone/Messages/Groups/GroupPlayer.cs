// A player as the Groups family 0x2B carries it (rewrite Phase 4, lane L1a; a record of this family only, so it lives
// next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A player block of the group packets (0.589 reader FUN_142d3fdc0) [P]: <c>{u64 guid, NameBlock name, u8 kind}</c>.
    /// The server writes kind 1 in invitations (the client's popup sends its answer only when each block's kind is 1-3,
    /// FUN_143350700 / FUN_142d535a0) and 0 in a member record; the kinds' meaning is open (OPEN-LEADS).
    /// </summary>
    public sealed class GroupPlayer : IZoneRecord
    {
        /// <summary>The smallest block on the wire: the guid, an empty name block and the kind.</summary>
        public const uint MinimumSize = 29;

        public ulong Guid { get; set; }
        public NameBlock Name { get; set; } = new();
        public byte Kind { get; set; }

        /// <summary>The block both processes write: the name as the first part (null = empty).</summary>
        public static GroupPlayer Of(ulong guid, string name, byte kind) => new()
        {
            Guid = guid,
            Name = new NameBlock { First = name ?? "" },
            Kind = kind,
        };

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Name = reader.ReadRecord<NameBlock>();
            Kind = reader.ReadU8();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteRecord(Name);
            writer.WriteU8(Kind);
        }
    }
}

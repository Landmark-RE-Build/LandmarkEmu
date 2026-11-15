// One friend as the Friend family 0x4D carries it (rewrite Phase 4, lane L1a; a record of this family only, so it lives
// next to its messages: FriendList and FriendAdd).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FriendData (0.589 reader FUN_14348c040) [P]: <c>{NameBlock name, u64 guid, bool online, offline: u64 last online
    /// (unix seconds); online: 4 × u32, bool (true: the next 3 × u32 are absent), [3 × u32], u32, bool, 5 × u32; then
    /// str}</c>. The online block's fields are presence / position data the server sends as zero (with
    /// <see cref="Unknown4"/> true, so <see cref="Unknown5"/> .. <see cref="Unknown7"/> are not on the wire); their meaning
    /// is open (OPEN-LEADS L66), as is the trailing string's (<see cref="Unknown15"/>, sent empty).
    /// </summary>
    public sealed class FriendData : IZoneRecord
    {
        /// <summary>The smallest entry on the wire: an offline friend with empty names and string.</summary>
        public const uint MinimumSize = 41;

        public NameBlock Name { get; set; } = new();
        public ulong Guid { get; set; }
        public bool Online { get; set; }
        /// <summary>Offline only: when the friend was last online, unix seconds (0 = unknown).</summary>
        public ulong LastOnline { get; set; }
        public uint Unknown0 { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        /// <summary>Online only: true leaves out <see cref="Unknown5"/> .. <see cref="Unknown7"/> (the server sends true).</summary>
        public bool Unknown4 { get; set; } = true;
        public uint Unknown5 { get; set; }
        public uint Unknown6 { get; set; }
        public uint Unknown7 { get; set; }
        public uint Unknown8 { get; set; }
        public bool Unknown9 { get; set; }
        public uint Unknown10 { get; set; }
        public uint Unknown11 { get; set; }
        public uint Unknown12 { get; set; }
        public uint Unknown13 { get; set; }
        public uint Unknown14 { get; set; }
        public string Unknown15 { get; set; } = "";

        /// <summary>
        /// The row both processes send (the world's Game/Social/Friends.cs and the social service): the name as the first
        /// part (null = empty), the online state, and for an offline friend the last-online time in unix seconds (null = 0).
        /// </summary>
        public static FriendData Of(ulong guid, string name, bool online, DateTime? lastOnline) => new()
        {
            Name = new NameBlock { First = name ?? "" },
            Guid = guid,
            Online = online,
            LastOnline = !online && lastOnline.HasValue
                ? (ulong)new DateTimeOffset(DateTime.SpecifyKind(lastOnline.Value, DateTimeKind.Utc)).ToUnixTimeSeconds() : 0ul,
        };

        public void Read(GamePacketReader reader)
        {
            Name = reader.ReadRecord<NameBlock>();
            Guid = reader.ReadU64();
            Online = reader.ReadBool();
            if (!Online)
                LastOnline = reader.ReadU64();
            else
            {
                Unknown0 = reader.ReadU32();
                Unknown1 = reader.ReadU32();
                Unknown2 = reader.ReadU32();
                Unknown3 = reader.ReadU32();
                Unknown4 = reader.ReadBool();
                if (!Unknown4)
                {
                    Unknown5 = reader.ReadU32();
                    Unknown6 = reader.ReadU32();
                    Unknown7 = reader.ReadU32();
                }
                Unknown8 = reader.ReadU32();
                Unknown9 = reader.ReadBool();
                Unknown10 = reader.ReadU32();
                Unknown11 = reader.ReadU32();
                Unknown12 = reader.ReadU32();
                Unknown13 = reader.ReadU32();
                Unknown14 = reader.ReadU32();
            }
            Unknown15 = reader.ReadStr();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteRecord(Name);
            writer.WriteU64(Guid);
            writer.WriteBool(Online);
            if (!Online)
                writer.WriteU64(LastOnline);
            else
            {
                writer.WriteU32(Unknown0);
                writer.WriteU32(Unknown1);
                writer.WriteU32(Unknown2);
                writer.WriteU32(Unknown3);
                writer.WriteBool(Unknown4);
                if (!Unknown4)
                {
                    writer.WriteU32(Unknown5);
                    writer.WriteU32(Unknown6);
                    writer.WriteU32(Unknown7);
                }
                writer.WriteU32(Unknown8);
                writer.WriteBool(Unknown9);
                writer.WriteU32(Unknown10);
                writer.WriteU32(Unknown11);
                writer.WriteU32(Unknown12);
                writer.WriteU32(Unknown13);
                writer.WriteU32(Unknown14);
            }
            writer.WriteStr(Unknown15);
        }
    }
}

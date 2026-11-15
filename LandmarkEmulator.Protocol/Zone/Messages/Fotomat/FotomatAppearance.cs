// The appearance block of Fotomat 0x98 sub 3 PlayerImageData (rewrite Phase 5 wave D1, lane L8; a record of this family
// only, so it lives next to its message).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The appearance block of <see cref="FotomatPlayerImageData"/> [P layout, ? meaning] (reader FUN_142eba940):
    /// <c>{u32, u32, u64, u32, u32 n + n × entry, {u32 n + n × {u32, u32, u32}, u32, str, u32, u32}
    /// (FUN_142b7ef60), u32 × 4, str}</c>. The server only ever sends it empty (every number 0, both lists empty, both
    /// strings ""), so the two lists are not modelled: a block whose list is not empty does not read
    /// (<see cref="InvalidDataException"/>). What the fields mean is an open lead.
    /// </summary>
    public sealed class FotomatAppearance : IZoneRecord
    {
        public uint Unknown0 { get; set; }
        public uint Unknown1 { get; set; }
        public ulong Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        public uint Unknown4 { get; set; }
        public string Unknown5 { get; set; } = "";
        public uint Unknown6 { get; set; }
        public uint Unknown7 { get; set; }
        public uint Unknown8 { get; set; }
        public uint Unknown9 { get; set; }
        public uint Unknown10 { get; set; }
        public uint Unknown11 { get; set; }
        public string Unknown12 { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU64();
            Unknown3 = reader.ReadU32();
            EmptyList(reader);
            EmptyList(reader);
            Unknown4 = reader.ReadU32();
            Unknown5 = reader.ReadStr();
            Unknown6 = reader.ReadU32();
            Unknown7 = reader.ReadU32();
            Unknown8 = reader.ReadU32();
            Unknown9 = reader.ReadU32();
            Unknown10 = reader.ReadU32();
            Unknown11 = reader.ReadU32();
            Unknown12 = reader.ReadStr();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
            writer.WriteU64(Unknown2);
            writer.WriteU32(Unknown3);
            writer.WriteU32(0);           // the first list, empty
            writer.WriteU32(0);           // the inner block's list, empty
            writer.WriteU32(Unknown4);
            writer.WriteStr(Unknown5);
            writer.WriteU32(Unknown6);
            writer.WriteU32(Unknown7);
            writer.WriteU32(Unknown8);
            writer.WriteU32(Unknown9);
            writer.WriteU32(Unknown10);
            writer.WriteU32(Unknown11);
            writer.WriteStr(Unknown12);
        }

        /// <summary>A list count that must be 0 (the lists' entries are not modelled).</summary>
        private static void EmptyList(GamePacketReader reader)
        {
            uint count = reader.ReadU32();
            if (count != 0)
                throw new InvalidDataException($"FotomatAppearance: a list of {count} entries (only empty lists are modelled).");
        }
    }
}

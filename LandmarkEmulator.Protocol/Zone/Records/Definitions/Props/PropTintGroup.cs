// PropTintGroup.cs: one tint group of the PropBase 0x17 AvailableTintsReply tint palette (rewrite step S2, the
// definition codecs; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One entry of the palette's tint group list (<see cref="PropTintPalette.Groups"/>). The client reads the list as
    /// a hash list (a list reader and an element reader): per entry a u32 hash key, then the group record
    /// {u32 +0x00, u32 +0x04, u32 +0x08, u32 +0x0C, set of tint ids +0x10 (u32 count, u32 each)}. The "+0x.." are the
    /// client record offsets. The captured palette has one group (key 1, id 1) holding all 59 tints
    /// (PropTintGroupMappings.txt in the client data).
    /// </summary>
    public sealed class PropTintGroup : IZoneRecord
    {
        /// <summary>The hash list key the client files the group under (1 in the capture, equal to <see cref="Id"/>).</summary>
        public uint Key { get; set; }

        /// <summary>Record +0x00: the group id.</summary>
        public uint Id { get; set; }

        /// <summary>Record +0x04: the group's name text id.</summary>
        public uint NameId { get; set; }

        /// <summary>Record +0x08: a u32, meaning not traced (0 in the capture).</summary>
        public uint Unknown08 { get; set; }

        /// <summary>Record +0x0C: a u32, meaning not traced (0 in the capture).</summary>
        public uint Unknown0C { get; set; }

        /// <summary>Record +0x10: the art tint ids of the group's tints (a set on the client; the wire order is kept).</summary>
        public List<uint> TintIds { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadUInt();
            Id = reader.ReadUInt();
            NameId = reader.ReadUInt();
            Unknown08 = reader.ReadUInt();
            Unknown0C = reader.ReadUInt();
            uint count = reader.ReadUInt();
            TintIds = new List<uint>();
            for (uint i = 0; i < count; i++)
                TintIds.Add(reader.ReadUInt());
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Key);
            writer.Write(Id);
            writer.Write(NameId);
            writer.Write(Unknown08);
            writer.Write(Unknown0C);
            writer.Write((uint)TintIds.Count);
            foreach (uint tintId in TintIds)
                writer.Write(tintId);
        }
    }
}

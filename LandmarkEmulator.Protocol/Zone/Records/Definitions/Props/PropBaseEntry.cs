// PropBaseEntry.cs: one prop definition of the PropBase 0x0A prop definition list (rewrite step S2, the definition
// codecs; docs/refactor-plan.md, "Static data"). Wire codec only: the JSON kind that holds these entries is declared in
// LandmarkEmulator.Definitions.

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One entry of the prop definition list (<see cref="PropBaseList"/>), as the client's list reader (0.695
    /// FUN_142faa9b0 and its element reader; 0.589 FUN_142f0bc80 is the same code) reads it into a 0x68-byte
    /// record. The wire order is not the record order: the model file, the prop id, the two names, then the numbers.
    /// The "+0x.." in the field docs are the client record offsets; the unknown fields are named by them.
    ///
    /// <para>Natural key: <see cref="PropId"/> (unique over the captured list, 3 to 3013). All strings of the captured
    /// list are valid UTF-8, so they are plain strings (the codec test proves the round trip).</para>
    /// </summary>
    public sealed class PropBaseEntry : IZoneRecord
    {
        /// <summary>Record +0x00: the model file (e.g. <c>Theme_Freeport_Lightsources_LampPosts_MetalStanding01.adr</c>).
        /// Not always a <c>.adr</c> name; empty for 5 captured props.</summary>
        public string ModelFile { get; set; } = "";

        /// <summary>Record +0x48: the prop definition id (the PropDefs id the client and the server place props by).</summary>
        public uint PropId { get; set; }

        /// <summary>Record +0x18: the internal name (<c>prop: internal: ...</c> in the capture); empty for 8 captured props.</summary>
        public string InternalName { get; set; } = "";

        /// <summary>Record +0x30: the second name. In the capture it is never empty and mostly repeats
        /// <see cref="InternalName"/>; the server's loader passes it to the prop effects table as the description.</summary>
        public string Text { get; set; } = "";

        /// <summary>Record +0x4C: an f32, meaning not traced (0.5 for 1,834 of 1,982 captured props, else 0.9 to 2.5).</summary>
        public float Unknown4C { get; set; }

        /// <summary>Record +0x50: an f32, meaning not traced (10.0 for 1,740 captured props, else 1.0 to 12.0).</summary>
        public float Unknown50 { get; set; }

        /// <summary>Record +0x54: the image set id (the prop's icon).</summary>
        public uint ImageSetId { get; set; }

        /// <summary>Record +0x58: a u32, meaning not traced (0 for 1,828 captured props; 11, 1 or 4 for the others).</summary>
        public uint Unknown58 { get; set; }

        /// <summary>Record +0x5C: a u32 flag, meaning not traced (0, 1 or 2 in the capture: 932 / 1,042 / 8 props).</summary>
        public uint Unknown5C { get; set; }

        /// <summary>Record +0x60: the model id (a Models.txt row id). The capture is from a later client build, so a few
        /// ids are missing from this client's table; the server's loader replaces those, this record keeps the wire value.</summary>
        public uint ModelId { get; set; }

        public void Read(GamePacketReader reader)
        {
            ModelFile = reader.ReadString();
            PropId = reader.ReadUInt();
            InternalName = reader.ReadString();
            Text = reader.ReadString();
            Unknown4C = reader.ReadSingle();
            Unknown50 = reader.ReadSingle();
            ImageSetId = reader.ReadUInt();
            Unknown58 = reader.ReadUInt();
            Unknown5C = reader.ReadUInt();
            ModelId = reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(ModelFile ?? "");
            writer.Write(PropId);
            writer.Write(InternalName ?? "");
            writer.Write(Text ?? "");
            writer.Write(Unknown4C);
            writer.Write(Unknown50);
            writer.Write(ImageSetId);
            writer.Write(Unknown58);
            writer.Write(Unknown5C);
            writer.Write(ModelId);
        }
    }
}

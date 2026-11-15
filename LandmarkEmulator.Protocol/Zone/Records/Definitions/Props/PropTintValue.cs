// PropTintValue.cs: one tint of the PropBase 0x17 AvailableTintsReply tint palette (rewrite step S2, the definition
// codecs; docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One entry of the palette's tint value list (<see cref="PropTintPalette.Tints"/>). The client reads the list as a
    /// hash list (a list reader and an element reader): per entry a u32 hash key, then the tint record
    /// {u32 +0x00, u32 +0x04, u32 +0x08, u32 +0x0C, string +0x10, u32 +0x28}. The "+0x.." are the client record offsets.
    /// The captured palette has 59 tints, art tint ids 1000 and up, each filed under its own art tint id.
    ///
    /// <para>The server reads two lookups from these records: the art tint id by <see cref="Alias"/> (a prop's tint) and
    /// the alias by <see cref="AliasHash"/> (the client's SetTint request sends only the hash).</para>
    /// </summary>
    public sealed class PropTintValue : IZoneRecord
    {
        /// <summary>The hash list key the client files the tint under (equal to <see cref="ArtTintId"/> for every captured tint).</summary>
        public uint Key { get; set; }

        /// <summary>Record +0x00: the art tint id.</summary>
        public uint ArtTintId { get; set; }

        /// <summary>Record +0x04: the tint's name text id.</summary>
        public uint NameId { get; set; }

        /// <summary>Record +0x08: the sort order in the tint tray.</summary>
        public uint SortOrder { get; set; }

        /// <summary>Record +0x0C: the image set id (the tint's swatch).</summary>
        public uint ImageSetId { get; set; }

        /// <summary>Record +0x10: the tint alias (e.g. <c>GlobalTint_OrchidBlue</c>; captured spellings are kept as they
        /// are, one has a space: <c>GlobalTint _Clover</c>).</summary>
        public string Alias { get; set; } = "";

        /// <summary>Record +0x28: the hash of <see cref="Alias"/> the client sends back in its SetTint request (kept as
        /// captured, not recomputed).</summary>
        public uint AliasHash { get; set; }

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadUInt();
            ArtTintId = reader.ReadUInt();
            NameId = reader.ReadUInt();
            SortOrder = reader.ReadUInt();
            ImageSetId = reader.ReadUInt();
            Alias = reader.ReadString();
            AliasHash = reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Key);
            writer.Write(ArtTintId);
            writer.Write(NameId);
            writer.Write(SortOrder);
            writer.Write(ImageSetId);
            writer.Write(Alias ?? "");
            writer.Write(AliasHash);
        }
    }
}

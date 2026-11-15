// ProfileDefinitionsBody.cs: the body of ReferenceData sub 3, the profile definitions, kept opaque (rewrite step S2,
// the definition codecs; docs/refactor-plan.md, "Static data"). The server sends the captured body at login.

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// The profile definitions, ReferenceData 0x2F sub 3 (the client's ClientProfileData packet), from the byte after
    /// the u16 sub: a u32 record count, then the records. Their layout is <b>not traced</b>, so they are kept as one
    /// opaque block (<see cref="RawRecords"/>) until it is (OPEN-LEADS); only then is the body split into records. The
    /// capture (<c>41-ReferenceDataProfileDefinitions</c>) has <see cref="Count"/> 218 and 22,236 bytes of records.
    ///
    /// <para><see cref="Count"/> is kept as read rather than computed: nothing ties it to <see cref="RawRecords"/> until
    /// the record layout is known, so Write puts back exactly what Read took.</para>
    /// </summary>
    public sealed class ProfileDefinitionsBody : IZoneRecord
    {
        /// <summary>The u32 record count at the start of the body.</summary>
        public uint Count { get; set; }

        /// <summary>Everything after the count: the <see cref="Count"/> profile records, undecoded.</summary>
        public byte[] RawRecords { get; set; } = Array.Empty<byte>();

        /// <summary>Reads the count and takes the rest of the body as the records.</summary>
        public void Read(GamePacketReader reader)
        {
            Count = reader.ReadUInt();
            RawRecords = reader.ReadBytes(reader.BytesRemaining);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Count);
            writer.WriteBytes(RawRecords ?? Array.Empty<byte>());
        }
    }
}

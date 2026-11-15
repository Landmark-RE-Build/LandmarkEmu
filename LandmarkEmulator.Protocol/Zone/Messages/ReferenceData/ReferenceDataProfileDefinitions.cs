// ReferenceData 0x2F sub 3 (S->C): ProfileDefinitions (rewrite step W3.2: the new form; the login burst sends it).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ReferenceData ProfileDefinitions (S→C): character profile (class) definitions. The server sends the client's own dump
    /// (since step S5 made from the definitions, Game/Content/Defs), so the records are kept as raw bytes
    /// after the u32 count: their layout is not modelled. Read used to loop over the count itself — an empty record per
    /// entry, so a forged count of 0xFFFFFFFF from a client (the opcode has a factory) allocated without bound on the
    /// world thread — and Write wrote only the count.
    /// <para>Sub 3 of ReferenceData 0x2F (u16 sub, S→C only), the client's ReferenceDataPacketClientProfileData (rewrite
    /// step W3.2: a legacy-form model on its opcode before). The client's packets of this sub, which no sweep row sends,
    /// have no reader any more (the old one read them into this model). The login burst (Game/Sessions/WorldEntry) sends
    /// <see cref="Of"/> the cached body.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ReferenceData, ReferenceDataSub.ProfileDefinitions, Direction.ToClient)]
    public sealed class ReferenceDataProfileDefinitions : ZoneMessage
    {
        /// <summary>The record count the packet starts with.</summary>
        public uint Count { get; set; }
        /// <summary>The records, as sent (layout not modelled).</summary>
        public byte[] Records { get; set; } = System.Array.Empty<byte>();

        /// <summary>The model of a whole body as the definitions make it (the u32 count, then the records).</summary>
        public static ReferenceDataProfileDefinitions Of(byte[] body)
        {
            var message = new ReferenceDataProfileDefinitions();
            message.Read(new GamePacketReader(body));
            return message;
        }

        public override void Read(GamePacketReader reader)
        {
            Count = reader.ReadUInt();
            Records = reader.ReadBytes(reader.BytesRemaining);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.Write(Count);
            writer.WriteBytes(Records ?? System.Array.Empty<byte>());
        }
    }
}

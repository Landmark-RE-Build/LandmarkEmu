// ReferenceData 0x2F sub 2 (S->C): ItemCategoryDefinitions (rewrite step W3.2: the new form; the login burst sends it).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ReferenceData ItemCategoryDefinitions (S→C): the item category list. The server sends the client's own dump
    /// (since step S5 made from the definitions, Game/Content/Defs), so the records are kept as raw bytes
    /// after the u32 count: their layout is not modelled. Read used to read only the count (leaving the records unread) and
    /// Write wrote a list's count but never its entries.
    /// <para>Sub 2 of ReferenceData 0x2F (u16 sub, S→C only), the client's ReferenceDataPacketItemCategoryDefinitions
    /// (rewrite step W3.2: a legacy-form model on its opcode before). The client's packets of this sub meet the old reader
    /// on the legacy path (ReferenceDataItemCategoryDefinitionsLegacyRead). The login burst (Game/Sessions/WorldEntry)
    /// sends <see cref="Of"/> the cached body.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ReferenceData, ReferenceDataSub.ItemCategoryDefinitions, Direction.ToClient)]
    public sealed class ReferenceDataItemCategoryDefinitions : ZoneMessage
    {
        /// <summary>The record count the packet starts with.</summary>
        public uint Count { get; set; }
        /// <summary>The records, as sent (layout not modelled).</summary>
        public byte[] Records { get; set; } = System.Array.Empty<byte>();

        /// <summary>The model of a whole body as the definitions make it (the u32 count, then the records).</summary>
        public static ReferenceDataItemCategoryDefinitions Of(byte[] body)
        {
            var message = new ReferenceDataItemCategoryDefinitions();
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

// ReferenceData 0x2F sub 2 from the client (rewrite step W3.2): the legacy reader the server-to-client model
// ReferenceDataItemCategoryDefinitions had, kept so a client that sends this server-only packet meets the receive path it always met (read, no
// handler); the ReferenceData sub sweep (Golden/Sweep/0x002F.txt) pins that.
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The legacy-form reader of ReferenceDataItemCategoryDefinitions (0x2F sub 2) on the legacy path: the u32 count, then the rest as
    /// bytes, as the old model read them (a body under four bytes throws). No handler: the server counts it unanswered, as
    /// before. The model the server sends is <see cref="ReferenceDataItemCategoryDefinitions"/>; this reader goes when the family's legacy
    /// path is retired (its sweep row "zero4", a well-formed empty list, would change: docs/packets/recipe.md "Retire").
    /// </summary>
    [ZoneMessage(ZoneMessageOpcode.ReferenceDataItemCategoryDefinitions)]
    public class ReferenceDataItemCategoryDefinitionsLegacyRead : IReadable
    {
        public uint Count { get; set; }
        public byte[] Records { get; set; } = System.Array.Empty<byte>();

        public void Read(GamePacketReader reader)
        {
            Count = reader.ReadUInt();
            Records = reader.ReadBytes(reader.BytesRemaining);
        }
    }
}

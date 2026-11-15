// ItemClassList.cs: the body of ReferenceData sub 1, the item class definitions (rewrite step S2, the definition
// codecs; docs/refactor-plan.md, "Static data"). The server sends it empty at login.

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// The item class definitions, ReferenceData 0x2F sub 1 (ItemClassDefinitions), from the byte after the u16 sub: a
    /// u32 count, then <see cref="ItemClassDefinition"/> entries of 32 bytes (the 0.695 client's reader).
    ///
    /// <para>There is no capture of this packet. The login sends it from a literal, the four bytes <c>00 00 00 00</c>
    /// (an empty list; WorldSession's reference-data step), and that is what an empty <see cref="Classes"/> writes.
    /// Whether live sent entries is not known.</para>
    /// </summary>
    public sealed class ItemClassList : IZoneRecord
    {
        /// <summary>The item classes, in wire order (empty as the server sends it).</summary>
        public List<ItemClassDefinition> Classes { get; set; } = new();

        public void Read(GamePacketReader reader)
            => Classes = ReferenceDataLists.Read<ItemClassDefinition>(reader, ItemClassDefinition.WireSize, "item classes");

        public void Write(GamePacketWriter writer)
            => ReferenceDataLists.Write(writer, Classes);
    }
}

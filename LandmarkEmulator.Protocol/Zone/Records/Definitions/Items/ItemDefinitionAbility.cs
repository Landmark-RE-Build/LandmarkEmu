// ItemDefinitionAbility.cs: one ability entry of an item definition record (rewrite step S2, the item definition
// codec). The abilities list of ItemDefinitionRecord; plan: docs/refactor-plan.md, "Static data".

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// An ability the item gives: one entry of <see cref="ItemDefinitionRecord.Abilities"/> (the client's list at
    /// definition +0x1b0, read by the 0.695 client's list and entry readers). The
    /// <c>+0x..</c> offsets below are the entry's own fields in the client.
    ///
    /// <para>Wire layout: u32 <see cref="AbilityId"/>, u32 <see cref="Type"/>, string <see cref="Input"/>, string
    /// <see cref="Category"/>, u32 <see cref="U4"/>, u8 <see cref="U5"/>. Strings are u32 length + UTF-8.</para>
    /// </summary>
    public sealed class ItemDefinitionAbility : IZoneRecord
    {
        /// <summary>The ability id (+0x00). The server finds the item that gives an ability by it.</summary>
        public uint AbilityId { get; set; }

        /// <summary>
        /// The ability's slot type (+0x04). Type 3 is the primary use (the pick's swing); the client picks a tool's
        /// mode (mining, logging, reaping) from which types the held item has.
        /// </summary>
        public uint Type { get; set; }

        /// <summary>The input name the ability is bound to (+0x10); empty on most items.</summary>
        public string Input { get; set; } = "";

        /// <summary>The ability's category name (+0x28), e.g. "Combat".</summary>
        public string Category { get; set; } = "";

        /// <summary>Not known yet (+0x08). Positional name from the research decoder.</summary>
        public uint U4 { get; set; }

        /// <summary>
        /// A flag (+0x40), not known yet. The client stores it as a bool (any non-zero byte is true). Every captured
        /// value is 0 or 1 (138 set, 36 clear over the 2,885 records of the live dump; the codec test checks the round
        /// trip), so it is a <c>bool</c> here; a value other than 0 / 1 would be written back as 1.
        /// </summary>
        public bool U5 { get; set; }

        public void Read(GamePacketReader reader)
        {
            AbilityId = reader.ReadUInt();
            Type = reader.ReadUInt();
            Input = reader.ReadString();
            Category = reader.ReadString();
            U4 = reader.ReadUInt();
            U5 = reader.ReadBool();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(AbilityId);
            writer.Write(Type);
            writer.Write(Input ?? "");
            writer.Write(Category ?? "");
            writer.Write(U4);
            writer.Write(U5);
        }
    }
}

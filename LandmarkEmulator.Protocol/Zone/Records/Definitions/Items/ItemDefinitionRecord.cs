// ItemDefinitionRecord.cs: the full item definition record of CommandBase 0x4B ItemDefinitions (and 0x4A
// ItemDefinitionReply, ClientUpdate ItemAdd, tooltips), every field, as the LZ4 block decompresses to it (rewrite
// step S2, the item definition codec). Plan: docs/refactor-plan.md, "Static data".

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One item definition: the bytes an entry's LZ4 block decompresses to (<see cref="ItemDefinitionList"/> does the
    /// LZ4 wrapping). Every field is kept, in wire order, so <c>Write(Read(bytes)) == bytes</c>; the codec test proves it
    /// for all 2,885 records of the live dump (44-CommandBase) and for the server-built ones.
    ///
    /// <para><b>Who reads it in the client</b> (0.695 addresses; the same machine code as 0.589): the record body
    /// is read by FUN_142c176d0, up to and including <see cref="InputSystems"/>; the LZ4 wrapper FUN_142c19850 that
    /// calls it then reads <see cref="GrantId"/>, <see cref="GrantAmount"/>, <see cref="Unknown240"/>,
    /// <see cref="UnknownF8"/> and <see cref="Stats"/> from the same decompressed buffer. Each field's doc gives its
    /// offset in the client's definition object (<c>+0x..</c>). The client reads leniently (a short record leaves the
    /// rest at 0); this codec does not: a short record throws.</para>
    ///
    /// <para><b>Names.</b> Fields whose meaning is known are named by it ([P] proven, [I] inferred, as noted).
    /// The others keep the positional names the research decoder gives them (<c>U7</c> ... <c>U59</c>; a named field
    /// notes its positional name where it has one), so a record exported to JSON can be compared with that decoder's
    /// output. The wrapper's fields the research decoder did not name are named by their client offset
    /// (<see cref="Unknown240"/>, <see cref="UnknownF8"/>). Text ids only: the record holds no client text (there is no
    /// <c>Name</c> / <c>Description</c> property, only <see cref="NameId"/> / <see cref="DescriptionId"/>).</para>
    ///
    /// <para><b>Strings</b> are u32 length + UTF-8; every captured one is valid UTF-8 (the round trip proves it).
    /// <b>Lists</b> are a u32 count, then the entries.</para>
    /// </summary>
    public sealed class ItemDefinitionRecord : IZoneRecord
    {
        // ---- the record body (client FUN_142c176d0) ------------------------------------------------------------

        /// <summary>The item definition id (+0x08), the record's key. Unique over the list.</summary>
        public uint Id { get; set; }

        /// <summary>
        /// First flag byte (+0x0c). Bit 3 (8) = stackable [I]; bit 7 (0x80) = NO_TRADE [P] (the tooltip's
        /// "no trade" line; the server reads it as ItemDefinition.NoTrade).
        /// </summary>
        public byte Flags0 { get; set; }

        /// <summary>Second flag byte (+0x0d). Bit 4 (16) is set on most "Recipe:" items [I]; the rest is not known yet.</summary>
        public byte Flags1 { get; set; }

        /// <summary>
        /// Third flag byte (+0x0e). Bit 7 (0x80) = UNIQUE_EQUIP [I]: set on exactly the 21 accessories of the live dump
        /// (the server reads it as ItemDefinition.UniqueEquip).
        /// </summary>
        public byte Flags2 { get; set; }

        /// <summary>The name's text id (+0x10).</summary>
        public uint NameId { get; set; }

        /// <summary>The description's text id (+0x14); 0 = none.</summary>
        public uint DescriptionId { get; set; }

        /// <summary>The icon (ImageSets id, +0x20).</summary>
        public uint ImageSetId { get; set; }

        /// <summary>Not known yet (+0x24).</summary>
        public uint U7 { get; set; }

        /// <summary>
        /// Not known yet (+0x28). One of the three values the client's auto-resupply check needs above 0 (with
        /// <see cref="U28"/> and <see cref="U29"/>) [P]; price-like [I].
        /// </summary>
        public uint U8 { get; set; }

        /// <summary>Not known yet (+0x2c).</summary>
        public uint U9 { get; set; }

        /// <summary>Not known yet (+0x30).</summary>
        public uint U10 { get; set; }

        /// <summary>The equipment slot (EquipmentSlotDefinitions id, +0x34): 2 = main hand, 4 = feet, 8 = chest ...; 0 = none.</summary>
        public uint EquipSlotId { get; set; }

        /// <summary>The model file (+0x38); empty for items without one.</summary>
        public string ModelFile { get; set; } = "";

        /// <summary>A string (+0x50), empty in every captured record. Probably the model's texture alias [I] (the same place as <see cref="U56"/> for the secondary model).</summary>
        public string U13 { get; set; } = "";

        /// <summary>Not known yet (+0xc8).</summary>
        public uint U14 { get; set; }

        /// <summary>
        /// The item's type [I] (+0xcc; positional U15): 1 on most items, 6 on the "Recipe:" items whose grant is a
        /// recipe, 45 on those whose grant is a prop (an exact split over the live dump; the server tells the two grant
        /// kinds apart by it).
        /// </summary>
        public uint TypeId { get; set; }

        /// <summary>Not known yet (+0xd0).</summary>
        public uint U16 { get; set; }

        /// <summary>The weapon's ambient composite effect id (+0xd4; positional U17); set on a handful of weapons, 0 elsewhere.</summary>
        public uint AmbientEffectId { get; set; }

        /// <summary>Not known yet (+0xd8).</summary>
        public uint U18 { get; set; }

        /// <summary>The smallest stack (+0xdc); 1 on all but two captured records (0).</summary>
        public uint MinStack { get; set; }

        /// <summary>Not known yet (+0xe0).</summary>
        public uint U20 { get; set; }

        /// <summary>The largest stack (+0xe4).</summary>
        public uint MaxStack { get; set; }

        /// <summary>The model's tint alias (+0x68); empty = the actor's own.</summary>
        public string TintAlias { get; set; } = "";

        /// <summary>Not known yet (+0xe8).</summary>
        public uint U23 { get; set; }

        /// <summary>Not known yet (+0xec).</summary>
        public uint U24 { get; set; }

        /// <summary>Not known yet (+0xf0).</summary>
        public uint U25 { get; set; }

        /// <summary>Not known yet (+0xf4).</summary>
        public uint U26 { get; set; }

        /// <summary>
        /// Not known yet (+0xf8). The client's LZ4 wrapper later writes <see cref="UnknownF8"/> to the same offset, so
        /// this value is overwritten in the client; 0 in every captured record.
        /// </summary>
        public uint U27 { get; set; }

        /// <summary>Not known yet (+0xfc). Needed above 0 by the client's auto-resupply check (see <see cref="U8"/>).</summary>
        public uint U28 { get; set; }

        /// <summary>Not known yet (+0x100). Needed above 0 by the client's auto-resupply check (see <see cref="U8"/>).</summary>
        public uint U29 { get; set; }

        /// <summary>Not known yet (+0x104).</summary>
        public uint U30 { get; set; }

        /// <summary>Not known yet (+0x108). Equal to <see cref="TypeId"/> on most captured records.</summary>
        public uint U31 { get; set; }

        /// <summary>Not known yet (+0x10c).</summary>
        public uint U32 { get; set; }

        /// <summary>A string (+0x110), empty in every captured record.</summary>
        public string U33 { get; set; } = "";

        /// <summary>A string (+0x128), empty in every captured record.</summary>
        public string U34 { get; set; } = "";

        /// <summary>Not known yet (+0x140).</summary>
        public uint U35 { get; set; }

        /// <summary>Not known yet (+0x144).</summary>
        public uint U36 { get; set; }

        /// <summary>Not known yet (+0x148).</summary>
        public uint U37 { get; set; }

        /// <summary>The prop this item places (PropDefs id, +0x14c; positional U38); 0 = none.</summary>
        public uint PropId { get; set; }

        /// <summary>Not known yet (+0x150).</summary>
        public uint U39 { get; set; }

        /// <summary>The quality (RefItemQuality id, +0x154): 0 common ... 4; colours the name.</summary>
        public uint Quality { get; set; }

        /// <summary>Not known yet (+0x158).</summary>
        public uint U41 { get; set; }

        /// <summary>Not known yet (+0x15c).</summary>
        public uint U42 { get; set; }

        /// <summary>Not known yet (+0x160).</summary>
        public uint U43 { get; set; }

        /// <summary>Not known yet (+0x164).</summary>
        public uint U44 { get; set; }

        /// <summary>The durability set (DurabilitySet id, +0x168; positional U45): 2 weapons, 3 armour, 0 = never wears.</summary>
        public uint DurabilitySetId { get; set; }

        /// <summary>Not known yet (+0x16c).</summary>
        public uint U46 { get; set; }

        /// <summary>The item's category ids (ReferenceData item categories, list at +0x190; positional U47).</summary>
        public List<uint> Categories { get; set; } = new();

        /// <summary>Not known yet (+0x170).</summary>
        public uint U48 { get; set; }

        /// <summary>Not known yet (+0x174).</summary>
        public uint U49 { get; set; }

        /// <summary>Not known yet (+0x178).</summary>
        public uint U50 { get; set; }

        /// <summary>Not known yet (+0x17c).</summary>
        public uint U51 { get; set; }

        /// <summary>Not known yet (+0x180).</summary>
        public uint U52 { get; set; }

        /// <summary>Not known yet (+0x1a8).</summary>
        public uint U53 { get; set; }

        /// <summary>The abilities the item gives (list at +0x1b0; positional U54).</summary>
        public List<ItemDefinitionAbility> Abilities { get; set; } = new();

        /// <summary>
        /// The second model (+0x80; positional U55) [P]: the shield of a sword-and-shield item, a bow's quiver, the left
        /// weapon of a pair. Empty for every other item.
        /// </summary>
        public string SecondaryModelFile { get; set; } = "";

        /// <summary>A string (+0x98; the second model's texture alias [I]), empty in every captured record.</summary>
        public string U56 { get; set; } = "";

        /// <summary>The second model's tint alias (+0xb0; positional U57) [P].</summary>
        public string SecondaryTintAlias { get; set; } = "";

        /// <summary>Not known yet (+0x184).</summary>
        public uint U58 { get; set; }

        /// <summary>
        /// The item's DynamicInputActionSystems ids (list at +0x1d0; positional U59) [P]: a weapon's or boot's input
        /// chain starts here. Empty for items without one. The last field of the record body.
        /// </summary>
        public List<uint> InputSystems { get; set; } = new();

        // ---- read by the LZ4 wrapper after the body (client FUN_142c19850) ---------------------------------------

        /// <summary>
        /// The grant (+0x238): what the item gives, by <see cref="TypeId"/>: a prop id (45), a recipe id (6), a title id,
        /// a server-side reward set. 0 = none.
        /// </summary>
        public uint GrantId { get; set; }

        /// <summary>The u32 after the grant (+0x23c); 0 on all but two captured records (20).</summary>
        public uint GrantAmount { get; set; }

        /// <summary>
        /// Not known yet (+0x240). 0 in every captured record. (The research decoder reads these 12 bytes, this field,
        /// <see cref="UnknownF8"/> and the <see cref="Stats"/> count, in another order; all are 0 in the dump.)
        /// </summary>
        public uint Unknown240 { get; set; }

        /// <summary>Not known yet: the client stores it at +0xf8, over <see cref="U27"/>. 0 in every captured record.</summary>
        public uint UnknownF8 { get; set; }

        /// <summary>The list the wrapper reads last (+0x248); empty in every captured record (see <see cref="ItemDefinitionStat"/>).</summary>
        public List<ItemDefinitionStat> Stats { get; set; } = new();

        // ---- codec -----------------------------------------------------------------------------------------------

        /// <summary>
        /// Reads a whole decompressed record: the record must end exactly at the end of <paramref name="bytes"/>
        /// (<see cref="InvalidDataException"/> when bytes are left over; a short record throws from the reader).
        /// </summary>
        public static ItemDefinitionRecord FromBytes(byte[] bytes)
        {
            var reader = new GamePacketReader(bytes);
            var record = new ItemDefinitionRecord();
            record.Read(reader);
            if (reader.BytesRemaining != 0)
                throw new InvalidDataException($"Item definition {record.Id}: {reader.BytesRemaining} byte(s) left over after the record.");
            return record;
        }

        /// <summary>The record's bytes (what its LZ4 block decompresses to).</summary>
        public byte[] ToBytes() => GamePacketWriter.Build(Write);

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadUInt();
            Flags0 = reader.ReadByte();
            Flags1 = reader.ReadByte();
            Flags2 = reader.ReadByte();
            NameId = reader.ReadUInt();
            DescriptionId = reader.ReadUInt();
            ImageSetId = reader.ReadUInt();
            U7 = reader.ReadUInt();
            U8 = reader.ReadUInt();
            U9 = reader.ReadUInt();
            U10 = reader.ReadUInt();
            EquipSlotId = reader.ReadUInt();
            ModelFile = reader.ReadString();
            U13 = reader.ReadString();
            U14 = reader.ReadUInt();
            TypeId = reader.ReadUInt();
            U16 = reader.ReadUInt();
            AmbientEffectId = reader.ReadUInt();
            U18 = reader.ReadUInt();
            MinStack = reader.ReadUInt();
            U20 = reader.ReadUInt();
            MaxStack = reader.ReadUInt();
            TintAlias = reader.ReadString();
            U23 = reader.ReadUInt();
            U24 = reader.ReadUInt();
            U25 = reader.ReadUInt();
            U26 = reader.ReadUInt();
            U27 = reader.ReadUInt();
            U28 = reader.ReadUInt();
            U29 = reader.ReadUInt();
            U30 = reader.ReadUInt();
            U31 = reader.ReadUInt();
            U32 = reader.ReadUInt();
            U33 = reader.ReadString();
            U34 = reader.ReadString();
            U35 = reader.ReadUInt();
            U36 = reader.ReadUInt();
            U37 = reader.ReadUInt();
            PropId = reader.ReadUInt();
            U39 = reader.ReadUInt();
            Quality = reader.ReadUInt();
            U41 = reader.ReadUInt();
            U42 = reader.ReadUInt();
            U43 = reader.ReadUInt();
            U44 = reader.ReadUInt();
            DurabilitySetId = reader.ReadUInt();
            U46 = reader.ReadUInt();
            Categories = ReadUInts(reader);
            U48 = reader.ReadUInt();
            U49 = reader.ReadUInt();
            U50 = reader.ReadUInt();
            U51 = reader.ReadUInt();
            U52 = reader.ReadUInt();
            U53 = reader.ReadUInt();
            Abilities = ReadList<ItemDefinitionAbility>(reader);
            SecondaryModelFile = reader.ReadString();
            U56 = reader.ReadString();
            SecondaryTintAlias = reader.ReadString();
            U58 = reader.ReadUInt();
            InputSystems = ReadUInts(reader);
            GrantId = reader.ReadUInt();
            GrantAmount = reader.ReadUInt();
            Unknown240 = reader.ReadUInt();
            UnknownF8 = reader.ReadUInt();
            Stats = ReadList<ItemDefinitionStat>(reader);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(Id);
            writer.Write(Flags0);
            writer.Write(Flags1);
            writer.Write(Flags2);
            writer.Write(NameId);
            writer.Write(DescriptionId);
            writer.Write(ImageSetId);
            writer.Write(U7);
            writer.Write(U8);
            writer.Write(U9);
            writer.Write(U10);
            writer.Write(EquipSlotId);
            writer.Write(ModelFile ?? "");
            writer.Write(U13 ?? "");
            writer.Write(U14);
            writer.Write(TypeId);
            writer.Write(U16);
            writer.Write(AmbientEffectId);
            writer.Write(U18);
            writer.Write(MinStack);
            writer.Write(U20);
            writer.Write(MaxStack);
            writer.Write(TintAlias ?? "");
            writer.Write(U23);
            writer.Write(U24);
            writer.Write(U25);
            writer.Write(U26);
            writer.Write(U27);
            writer.Write(U28);
            writer.Write(U29);
            writer.Write(U30);
            writer.Write(U31);
            writer.Write(U32);
            writer.Write(U33 ?? "");
            writer.Write(U34 ?? "");
            writer.Write(U35);
            writer.Write(U36);
            writer.Write(U37);
            writer.Write(PropId);
            writer.Write(U39);
            writer.Write(Quality);
            writer.Write(U41);
            writer.Write(U42);
            writer.Write(U43);
            writer.Write(U44);
            writer.Write(DurabilitySetId);
            writer.Write(U46);
            WriteUInts(writer, Categories);
            writer.Write(U48);
            writer.Write(U49);
            writer.Write(U50);
            writer.Write(U51);
            writer.Write(U52);
            writer.Write(U53);
            WriteList(writer, Abilities);
            writer.Write(SecondaryModelFile ?? "");
            writer.Write(U56 ?? "");
            writer.Write(SecondaryTintAlias ?? "");
            writer.Write(U58);
            WriteUInts(writer, InputSystems);
            writer.Write(GrantId);
            writer.Write(GrantAmount);
            writer.Write(Unknown240);
            writer.Write(UnknownF8);
            WriteList(writer, Stats);
        }

        /// <summary>A u32 count, then that many u32s. The list is not pre-sized from the count (it comes from the data).</summary>
        private static List<uint> ReadUInts(GamePacketReader reader)
        {
            uint count = reader.ReadUInt();
            var values = new List<uint>();
            for (uint i = 0; i < count; i++)
                values.Add(reader.ReadUInt());
            return values;
        }

        private static void WriteUInts(GamePacketWriter writer, List<uint> values)
        {
            writer.Write((uint)(values?.Count ?? 0));
            if (values != null)
                foreach (uint value in values)
                    writer.Write(value);
        }

        /// <summary>A u32 count, then that many records.</summary>
        private static List<T> ReadList<T>(GamePacketReader reader) where T : IZoneRecord, new()
        {
            uint count = reader.ReadUInt();
            var records = new List<T>();
            for (uint i = 0; i < count; i++)
            {
                var record = new T();
                record.Read(reader);
                records.Add(record);
            }
            return records;
        }

        private static void WriteList<T>(GamePacketWriter writer, List<T> records) where T : IZoneRecord
        {
            writer.Write((uint)(records?.Count ?? 0));
            if (records != null)
                foreach (T record in records)
                    record.Write(writer);
        }
    }
}

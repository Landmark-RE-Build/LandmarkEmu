// AchievementRewardEntry.cs: one entry of a reward bundle in the goal definitions (rewrite step S2, the definition
// wire codecs; docs/refactor-plan.md, "Static data"). Read and written by AchievementRewardBundle.

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// One entry of a <see cref="AchievementRewardBundle"/>: a u32 entry type, then that entry class's own reader. The
    /// client creates the class from the type (entry factory 0.589 FUN_143ac8420, and the 0.695 one), and every class
    /// starts with the common header of RewardBundleEntryBase (reader 0.695 FUN_143b86880 and the function it calls; the client also
    /// has a writer). Property names ending in a hex number are that header's object offsets; the order below is the
    /// wire order.
    ///
    /// <para><b>Entry types</b> (reader per class, from the 0.589 factory): 3 Experience, 0x0C Token, 0x12 WheelSpin,
    /// 0x13 Trophy, 0x14 ClientExitUrl, 0x17 Attribute read the header only; 6 QuestAdd, 7 ProfileAdd, 8 AbilityLine,
    /// 0x0A CollectionAdd, 0x0E Recipe, 0x16 AbilityEntry, 0x19 PropRecipe read one more u32
    /// (<see cref="Unknown68"/>); 1 Item reads the header and, only when the bundle's
    /// <see cref="AchievementRewardBundle.IncludeItemData"/> is set, an item definition (not decoded). Any other type
    /// is refused (its reader is not decoded): see <see cref="IsKnownType"/>.</para>
    ///
    /// <para>Live values (the goal capture, 183 entries): every entry is type 1 (Item) without item data, with an empty
    /// string and both flags false.</para>
    /// </summary>
    public sealed class AchievementRewardEntry : IZoneRecord
    {
        /// <summary>Entry type 1, Item (the only type in the goal capture).</summary>
        public const uint ItemType = 1;

        /// <summary>The entry type (picks the entry class and its reader, see the class remarks).</summary>
        public uint Type { get; set; } = ItemType;
        /// <summary>+0x18 flag, the header's first field [P]. Live: false.</summary>
        public bool Unknown18 { get; set; }
        /// <summary>+0x28 the entry's icon (the bundle's <see cref="AchievementRewardBundle.IconId"/> falls back to it) [P].</summary>
        public uint IconId { get; set; }
        /// <summary>+0x2C u32 [P]. Meaning not traced.</summary>
        public uint Unknown2C { get; set; }
        /// <summary>+0x1C the entry's name (text id; the bundle's name falls back to it) [P].</summary>
        public uint NameTextId { get; set; }
        /// <summary>+0x30 count (e.g. how many Lumens or items) [P].</summary>
        public uint Count { get; set; }
        /// <summary>+0x34 item definition id (type 1; the reward item the server's goal table lists) [P].</summary>
        public uint ItemDefinitionId { get; set; }
        /// <summary>+0x38 u32 [P]. Meaning not traced.</summary>
        public uint Unknown38 { get; set; }
        /// <summary>+0x40 a string (u32 length + bytes) [P]. Meaning not traced. Live: empty on every entry.</summary>
        public string Unknown40 { get; set; } = "";
        /// <summary>+0x58 u32 [P]. Meaning not traced.</summary>
        public uint Unknown58 { get; set; }
        /// <summary>+0x5C flag [P]. Meaning not traced. Live: false.</summary>
        public bool Unknown5C { get; set; }
        /// <summary>+0x60 u32 [P]. Meaning not traced.</summary>
        public uint Unknown60 { get; set; }
        /// <summary>+0x64 u32, the header's last field [P]. Meaning not traced.</summary>
        public uint Unknown64 { get; set; }
        /// <summary>
        /// +0x68 the one extra u32 of the types that have it (<see cref="HasUnknown68"/>; e.g. one 0.695 type's reader reads
        /// the header, then this) [P]. Not on the wire for the other types, where it must stay 0.
        /// </summary>
        public uint Unknown68 { get; set; }

        /// <summary>Whether this codec knows the layout of an entry of <paramref name="type"/>.</summary>
        public static bool IsKnownType(uint type) => type switch
        {
            ItemType or 3 or 0x0C or 0x12 or 0x13 or 0x14 or 0x17 => true,
            _ => HasUnknown68(type),
        };

        /// <summary>Whether an entry of <paramref name="type"/> carries <see cref="Unknown68"/> after the header.</summary>
        public static bool HasUnknown68(uint type) => type is 6 or 7 or 8 or 0x0A or 0x0E or 0x16 or 0x19;

        public void Read(GamePacketReader reader)
        {
            Type = reader.ReadUInt();
            if (!IsKnownType(Type))
                throw new InvalidDataException($"Reward entry type {Type}: its reader is not decoded.");
            Unknown18 = reader.ReadBool();
            IconId = reader.ReadUInt();
            Unknown2C = reader.ReadUInt();
            NameTextId = reader.ReadUInt();
            Count = reader.ReadUInt();
            ItemDefinitionId = reader.ReadUInt();
            Unknown38 = reader.ReadUInt();
            Unknown40 = reader.ReadString();
            Unknown58 = reader.ReadUInt();
            Unknown5C = reader.ReadBool();
            Unknown60 = reader.ReadUInt();
            Unknown64 = reader.ReadUInt();
            Unknown68 = HasUnknown68(Type) ? reader.ReadUInt() : 0;
        }

        public void Write(GamePacketWriter writer)
        {
            if (!IsKnownType(Type))
                throw new InvalidDataException($"Reward entry type {Type}: its layout is not decoded.");
            if (!HasUnknown68(Type) && Unknown68 != 0)
                throw new InvalidDataException($"Reward entry type {Type} has no Unknown68 field, but it is {Unknown68}.");
            writer.Write(Type);
            writer.Write(Unknown18);
            writer.Write(IconId);
            writer.Write(Unknown2C);
            writer.Write(NameTextId);
            writer.Write(Count);
            writer.Write(ItemDefinitionId);
            writer.Write(Unknown38);
            writer.Write(Unknown40 ?? "");
            writer.Write(Unknown58);
            writer.Write(Unknown5C);
            writer.Write(Unknown60);
            writer.Write(Unknown64);
            if (HasUnknown68(Type))
                writer.Write(Unknown68);
        }
    }
}

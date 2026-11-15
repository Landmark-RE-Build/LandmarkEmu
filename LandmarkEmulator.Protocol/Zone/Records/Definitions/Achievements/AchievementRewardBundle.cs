// AchievementRewardBundle.cs: the reward bundle of a goal and of each of its objectives, as the goal definitions carry
// it (rewrite step S2, the definition wire codecs; docs/refactor-plan.md, "Static data"). The same layout as the
// message model RewardBundle, written here as a JSON-ready definition record.

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// A reward bundle, the client's ClientRewardBundle (base RewardBundleBase). Reader 0.695 FUN_142c2f040 (0.589
    /// FUN_142b95550, same code). Properties ending in a hex number are object offsets (the bundle is filled through
    /// fields and virtual setters); the order below is the wire order.
    ///
    /// <para>What the client reads (0.695): the reward packet handler reads <see cref="Experience"/>,
    /// <see cref="Coins"/> and the entries; the Journal reads the entries only. The other fields have no reader found
    /// in the 0.695 decompile.</para>
    ///
    /// <para>Live values (the goal capture, 2,089 bundles): 1,946 have no entries, and all of those have
    /// <see cref="IconId"/> and <see cref="NameTextId"/> = 0xFFFFFFFF and every other field 0; the defaults here are
    /// those values. The 143 others differ only in their entries, icon, name, <see cref="RecipientId"/> and
    /// <see cref="BundleId"/>.</para>
    /// </summary>
    public sealed class AchievementRewardBundle : IZoneRecord
    {
        /// <summary>
        /// +0x20E0: handed to every entry before it reads; an Item entry then also carries an item definition [P]. This
        /// codec does not decode that item definition and refuses a bundle that would need it. Live: false.
        /// </summary>
        public bool IncludeItemData { get; set; }
        /// <summary>+0x7C coins (currency 0; the reward packet's coin amount) [P]. Live: 0.</summary>
        public uint Coins { get; set; }
        /// <summary>+0x80 the other currencies (u32 count, then {currency id, amount}) [P]. Live: none.</summary>
        public List<AchievementRewardCurrency> Currencies { get; set; } = new();
        /// <summary>+0x74 experience (the reward packet's experience amount) [P]. Live: 0.</summary>
        public uint Experience { get; set; }
        /// <summary>+0x78 u32. No reader found [P]. Live: 0.</summary>
        public uint Unknown78 { get; set; }
        /// <summary>+0x20A8 u32. No reader found [P]. Live: 0.</summary>
        public uint Unknown20A8 { get; set; }
        /// <summary>+0x20D0 64-bit value (signed in the client). No reader found [P]. Live: 0.</summary>
        public ulong Unknown20D0 { get; set; }
        /// <summary>+0x20D8 u32. No reader found [P]. Live: 0.</summary>
        public uint Unknown20D8 { get; set; }
        /// <summary>+0x20B0 u32. No reader found [P]. Live: 0.</summary>
        public uint Unknown20B0 { get; set; }
        /// <summary>+0x20B4 u32. No reader found [P]. Live: 0.</summary>
        public uint Unknown20B4 { get; set; }
        /// <summary>+0x20B8 u32. No reader found [P]. Live: 0.</summary>
        public uint Unknown20B8 { get; set; }
        /// <summary>+0x20BC u32. No reader found [P]. Live: 0.</summary>
        public uint Unknown20BC { get; set; }
        /// <summary>+0x20E8 u64. The reward packet handler fetches it but never uses it [P]. Live: 0.</summary>
        public ulong Unknown20E8 { get; set; }
        /// <summary>
        /// +0x20F0 u64. No reader found [P]. Live: the captured character's own guid on the 143 bundles with entries, 0
        /// on the empty ones, so the receiving character [I]. A per-character field: the server writes the receiving
        /// player's guid there when it sends the goals (the captured value only matters for the dump round trip).
        /// </summary>
        public ulong RecipientId { get; set; }
        /// <summary>
        /// +0x20C4 the bundle's icon; 0xFFFFFFFF = use the first entry's icon [P]. Live: 0xFFFFFFFF on empty bundles,
        /// the first entry's icon on all others.
        /// </summary>
        public uint IconId { get; set; } = uint.MaxValue;
        /// <summary>
        /// +0x20C8 the bundle's name (text id); 0xFFFFFFFF = use the first entry's name [P]. Live: 0xFFFFFFFF on empty
        /// bundles, else the first entry's name.
        /// </summary>
        public uint NameTextId { get; set; } = uint.MaxValue;
        /// <summary>The entries (u32 count, then each entry with its type first).</summary>
        public List<AchievementRewardEntry> Entries { get; set; } = new();
        /// <summary>
        /// +0x20AC u32, read last. No reader found [P]. Live: 0 on empty bundles, else one number per reward tier (933,
        /// 934, 935, 936, 942, 968, 1051): the live server's reward (table) id [I].
        /// </summary>
        public uint BundleId { get; set; }

        public void Read(GamePacketReader reader)
        {
            IncludeItemData = reader.ReadBool();
            Coins = reader.ReadUInt();
            uint currencies = reader.ReadUInt();
            Currencies = new List<AchievementRewardCurrency>();
            for (uint i = 0; i < currencies; i++)
            {
                var currency = new AchievementRewardCurrency();
                currency.Read(reader);
                Currencies.Add(currency);
            }
            Experience = reader.ReadUInt();
            Unknown78 = reader.ReadUInt();
            Unknown20A8 = reader.ReadUInt();
            Unknown20D0 = reader.ReadULong();
            Unknown20D8 = reader.ReadUInt();
            Unknown20B0 = reader.ReadUInt();
            Unknown20B4 = reader.ReadUInt();
            Unknown20B8 = reader.ReadUInt();
            Unknown20BC = reader.ReadUInt();
            Unknown20E8 = reader.ReadULong();
            RecipientId = reader.ReadULong();
            IconId = reader.ReadUInt();
            NameTextId = reader.ReadUInt();
            uint entries = reader.ReadUInt();
            Entries = new List<AchievementRewardEntry>();
            for (uint i = 0; i < entries; i++)
            {
                var entry = new AchievementRewardEntry();
                entry.Read(reader);
                if (IncludeItemData && entry.Type == AchievementRewardEntry.ItemType)
                    throw new InvalidDataException("Reward bundle with item data: the item entry's item definition is not decoded.");
                Entries.Add(entry);
            }
            BundleId = reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(IncludeItemData);
            writer.Write(Coins);
            writer.Write((uint)Currencies.Count);
            foreach (AchievementRewardCurrency currency in Currencies)
                currency.Write(writer);
            writer.Write(Experience);
            writer.Write(Unknown78);
            writer.Write(Unknown20A8);
            writer.Write(Unknown20D0);
            writer.Write(Unknown20D8);
            writer.Write(Unknown20B0);
            writer.Write(Unknown20B4);
            writer.Write(Unknown20B8);
            writer.Write(Unknown20BC);
            writer.Write(Unknown20E8);
            writer.Write(RecipientId);
            writer.Write(IconId);
            writer.Write(NameTextId);
            writer.Write((uint)Entries.Count);
            foreach (AchievementRewardEntry entry in Entries)
            {
                if (IncludeItemData && entry.Type == AchievementRewardEntry.ItemType)
                    throw new InvalidDataException("Reward bundle with item data: the item entry's item definition is not decoded.");
                entry.Write(writer);
            }
            writer.Write(BundleId);
        }
    }

    /// <summary>
    /// One currency of a reward bundle (bundle +0x80 HashListMap, reader 0.695 FUN_142c35320: key = currency id, value =
    /// amount; currency 0 is <see cref="AchievementRewardBundle.Coins"/>) [P].
    /// </summary>
    public sealed class AchievementRewardCurrency : IZoneRecord
    {
        /// <summary>The currency id (the map key).</summary>
        public uint CurrencyId { get; set; }
        /// <summary>The amount.</summary>
        public uint Quantity { get; set; }

        public void Read(GamePacketReader reader)
        {
            CurrencyId = reader.ReadUInt();
            Quantity = reader.ReadUInt();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.Write(CurrencyId);
            writer.Write(Quantity);
        }
    }
}

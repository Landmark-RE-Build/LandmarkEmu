// One store bundle of the InGamePurchase 0x45 StoreBundles message (rewrite Phase 4 lane L8; a record of this family
// only, so it lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One bundle of <see cref="InGamePurchaseStoreBundles"/>: the u32 hash key (+0xfe8, FUN_1432330d0), then an
    /// AppStoreBundleDefinition (FUN_14322cae0), which is a StoreBundleDefinition (FUN_14322d330), the store part
    /// (FUN_14322fa80) and its own fields [P layout]. Column names are the row filler's (FUN_143703740 with
    /// FUN_1436fcd40); offsets are the client object's. A non-zero <see cref="PlayerStudioCreator"/> or a non-empty
    /// <see cref="PlayerStudioName"/> marks a Player Studio product, which the client may drop ("Ignoring bundle ...
    /// because Player Studio is not allowed", FUN_143579260 / FUN_1432625d0), so the server leaves both empty. Every
    /// field marked [?] is one the server always sent as 0 / "" / false.
    /// </summary>
    public sealed class StoreBundleDefinition : IZoneRecord
    {
        /// <summary>The smallest bundle on the wire (empty strings and lists).</summary>
        public const uint MinimumSize = 212;

        /// <summary>The hash key the client files the bundle under (+0xfe8); the server sends the bundle id.</summary>
        public uint Key { get; set; }

        // ---- StoreBundleDefinition (FUN_14322d330) ----

        /// <summary>+0x178 BundleId.</summary>
        public uint BundleId { get; set; }
        /// <summary>+0x17c Name: a text id (the Parlor's MarketName, FUN_1430a37a0).</summary>
        public uint NameId { get; set; }
        /// <summary>+0x180 Description: a text id.</summary>
        public uint DescriptionId { get; set; }
        /// <summary>+0x184 [?].</summary>
        public uint Unknown184 { get; set; }
        /// <summary>+0x20 ImageSetId (the column parses it as a number, FUN_142b213d0); "" for none.</summary>
        public string ImageSetId { get; set; } = "";
        /// <summary>+0x38 ImageTintValue / AvailableTintGroupId (parsed the same way); "" for none.</summary>
        public string ImageTint { get; set; } = "";
        /// <summary>+0x1a1 IsTintable.</summary>
        public bool IsTintable { get; set; }
        /// <summary>+0x50 [?].</summary>
        public string Unknown50 { get; set; } = "";
        /// <summary>+0x188 CurrencyId [?: no UI reads it].</summary>
        public uint CurrencyId { get; set; }
        /// <summary>+0x18c CurrencyPrice: the base price (MarketCost, FUN_143c2c370).</summary>
        public uint CurrencyPrice { get; set; }
        /// <summary>+0x190 AltCurrencyId [?].</summary>
        public uint AltCurrencyId { get; set; }
        /// <summary>+0x194 AltCurrencyPrice [?].</summary>
        public uint AltCurrencyPrice { get; set; }
        /// <summary>+0x198 [?].</summary>
        public uint Unknown198 { get; set; }
        /// <summary>+0x08 [?].</summary>
        public ulong Unknown08 { get; set; }
        /// <summary>+0x10 [?].</summary>
        public ulong Unknown10 { get; set; }
        /// <summary>+0x19c [?].</summary>
        public uint Unknown19C { get; set; }
        /// <summary>+0x1a0 [?].</summary>
        public bool Unknown1A0 { get; set; }
        /// <summary>The bundle's items (FUN_1432337c0 / FUN_14322d0a0).</summary>
        public List<StoreBundleItem> Items { get; set; } = new();
        /// <summary>The u32 n × {u32, u32} list after the items (FUN_143233f30) [?].</summary>
        public List<StoreBundlePair> Pairs { get; set; } = new();

        // ---- the store part (FUN_14322fa80) ----

        /// <summary>+0x1a8 StoreId: AddStoreBundle matches it to the store.</summary>
        public uint StoreId { get; set; }
        /// <summary>+0x1ac CategoryId (the client has no store categories on this server).</summary>
        public uint CategoryId { get; set; }
        /// <summary>+0x1d3 on sale.</summary>
        public bool OnSale { get; set; }
        /// <summary>+0x1b0 the terms text.</summary>
        public uint TermsText { get; set; }
        /// <summary>+0x1b4 MaxPerOrder.</summary>
        public uint MaxPerOrder { get; set; }
        /// <summary>+0x1b8 [?].</summary>
        public uint Unknown1B8 { get; set; }
        /// <summary>+0x1bc [?].</summary>
        public uint Unknown1BC { get; set; }
        /// <summary>+0x1c0 [?].</summary>
        public uint Unknown1C0 { get; set; }
        /// <summary>+0x1c4 DiscountType.</summary>
        public uint DiscountType { get; set; }
        /// <summary>+0x1c8 DiscountValue.</summary>
        public uint DiscountValue { get; set; }
        /// <summary>+0x1cc [?].</summary>
        public uint Unknown1CC { get; set; }
        /// <summary>+0x1d0 [?].</summary>
        public bool Unknown1D0 { get; set; }
        /// <summary>+0x1d1 IsNewItem.</summary>
        public bool IsNewItem { get; set; }
        /// <summary>+0x1d2 IsViewOnly.</summary>
        public bool IsViewOnly { get; set; }

        // ---- AppStoreBundleDefinition's own fields (FUN_14322cae0) ----

        /// <summary>+0x1d8 [?].</summary>
        public uint Unknown1D8 { get; set; }
        /// <summary>+0x1dc the sale price.</summary>
        public uint SalePrice { get; set; }
        /// <summary>+0x1e0 IsPrimaryItemDisplayBundle / IsMemberOnly.</summary>
        public uint IsMemberOnly { get; set; }
        /// <summary>+0x1e4 [?].</summary>
        public uint Unknown1E4 { get; set; }
        /// <summary>+0x1e8 IsItemOfTheDay.</summary>
        public uint IsItemOfTheDay { get; set; }
        /// <summary>+0x1ec IsMemberOnlyItemOfTheDay.</summary>
        public uint IsMemberOnlyItemOfTheDay { get; set; }
        /// <summary>+0x1f0 OverrideAppearance.</summary>
        public string OverrideAppearance { get; set; } = "";
        /// <summary>+0x208 OverrideCameraId.</summary>
        public uint OverrideCameraId { get; set; }
        /// <summary>+0x278 HasSaleSchedule when &gt; 0.</summary>
        public uint SaleSchedule { get; set; }
        /// <summary>+0x28c [?].</summary>
        public uint Unknown28C { get; set; }
        /// <summary>+0x290 MemberSalePrice [?: shown by no UI].</summary>
        public uint MemberSalePrice { get; set; }
        /// <summary>+0x294 [?].</summary>
        public uint Unknown294 { get; set; }
        /// <summary>+0x210 the Player Studio creator (0: not a Player Studio product).</summary>
        public ulong PlayerStudioCreator { get; set; }
        /// <summary>+0x218 PlayerStudioDisplayName ("": not a Player Studio product).</summary>
        public string PlayerStudioName { get; set; } = "";
        /// <summary>+0x298 [?].</summary>
        public uint Unknown298 { get; set; }
        /// <summary>+0x29c [?].</summary>
        public uint Unknown29C { get; set; }
        /// <summary>+0x2a0 [?].</summary>
        public uint Unknown2A0 { get; set; }
        /// <summary>+0x2a4 [?].</summary>
        public bool Unknown2A4 { get; set; }
        /// <summary>+0x2b0 [?].</summary>
        public ulong Unknown2B0 { get; set; }
        /// <summary>+0x2a8 [?].</summary>
        public uint Unknown2A8 { get; set; }
        /// <summary>+0x3f4 [?].</summary>
        public bool Unknown3F4 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Key = reader.ReadU32();
            BundleId = reader.ReadU32();
            NameId = reader.ReadU32();
            DescriptionId = reader.ReadU32();
            Unknown184 = reader.ReadU32();
            ImageSetId = reader.ReadStr();
            ImageTint = reader.ReadStr();
            IsTintable = reader.ReadBool();
            Unknown50 = reader.ReadStr();
            CurrencyId = reader.ReadU32();
            CurrencyPrice = reader.ReadU32();
            AltCurrencyId = reader.ReadU32();
            AltCurrencyPrice = reader.ReadU32();
            Unknown198 = reader.ReadU32();
            Unknown08 = reader.ReadU64();
            Unknown10 = reader.ReadU64();
            Unknown19C = reader.ReadU32();
            Unknown1A0 = reader.ReadBool();
            Items = reader.ReadRecords<StoreBundleItem>(StoreBundleItem.MinimumSize);
            Pairs = reader.ReadRecords<StoreBundlePair>(StoreBundlePair.MinimumSize);
            StoreId = reader.ReadU32();
            CategoryId = reader.ReadU32();
            OnSale = reader.ReadBool();
            TermsText = reader.ReadU32();
            MaxPerOrder = reader.ReadU32();
            Unknown1B8 = reader.ReadU32();
            Unknown1BC = reader.ReadU32();
            Unknown1C0 = reader.ReadU32();
            DiscountType = reader.ReadU32();
            DiscountValue = reader.ReadU32();
            Unknown1CC = reader.ReadU32();
            Unknown1D0 = reader.ReadBool();
            IsNewItem = reader.ReadBool();
            IsViewOnly = reader.ReadBool();
            Unknown1D8 = reader.ReadU32();
            SalePrice = reader.ReadU32();
            IsMemberOnly = reader.ReadU32();
            Unknown1E4 = reader.ReadU32();
            IsItemOfTheDay = reader.ReadU32();
            IsMemberOnlyItemOfTheDay = reader.ReadU32();
            OverrideAppearance = reader.ReadStr();
            OverrideCameraId = reader.ReadU32();
            SaleSchedule = reader.ReadU32();
            Unknown28C = reader.ReadU32();
            MemberSalePrice = reader.ReadU32();
            Unknown294 = reader.ReadU32();
            PlayerStudioCreator = reader.ReadU64();
            PlayerStudioName = reader.ReadStr();
            Unknown298 = reader.ReadU32();
            Unknown29C = reader.ReadU32();
            Unknown2A0 = reader.ReadU32();
            Unknown2A4 = reader.ReadBool();
            Unknown2B0 = reader.ReadU64();
            Unknown2A8 = reader.ReadU32();
            Unknown3F4 = reader.ReadBool();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Key);
            writer.WriteU32(BundleId);
            writer.WriteU32(NameId);
            writer.WriteU32(DescriptionId);
            writer.WriteU32(Unknown184);
            writer.WriteStr(ImageSetId);
            writer.WriteStr(ImageTint);
            writer.WriteBool(IsTintable);
            writer.WriteStr(Unknown50);
            writer.WriteU32(CurrencyId);
            writer.WriteU32(CurrencyPrice);
            writer.WriteU32(AltCurrencyId);
            writer.WriteU32(AltCurrencyPrice);
            writer.WriteU32(Unknown198);
            writer.WriteU64(Unknown08);
            writer.WriteU64(Unknown10);
            writer.WriteU32(Unknown19C);
            writer.WriteBool(Unknown1A0);
            writer.WriteRecords(Items);
            writer.WriteRecords(Pairs);
            writer.WriteU32(StoreId);
            writer.WriteU32(CategoryId);
            writer.WriteBool(OnSale);
            writer.WriteU32(TermsText);
            writer.WriteU32(MaxPerOrder);
            writer.WriteU32(Unknown1B8);
            writer.WriteU32(Unknown1BC);
            writer.WriteU32(Unknown1C0);
            writer.WriteU32(DiscountType);
            writer.WriteU32(DiscountValue);
            writer.WriteU32(Unknown1CC);
            writer.WriteBool(Unknown1D0);
            writer.WriteBool(IsNewItem);
            writer.WriteBool(IsViewOnly);
            writer.WriteU32(Unknown1D8);
            writer.WriteU32(SalePrice);
            writer.WriteU32(IsMemberOnly);
            writer.WriteU32(Unknown1E4);
            writer.WriteU32(IsItemOfTheDay);
            writer.WriteU32(IsMemberOnlyItemOfTheDay);
            writer.WriteStr(OverrideAppearance);
            writer.WriteU32(OverrideCameraId);
            writer.WriteU32(SaleSchedule);
            writer.WriteU32(Unknown28C);
            writer.WriteU32(MemberSalePrice);
            writer.WriteU32(Unknown294);
            writer.WriteU64(PlayerStudioCreator);
            writer.WriteStr(PlayerStudioName);
            writer.WriteU32(Unknown298);
            writer.WriteU32(Unknown29C);
            writer.WriteU32(Unknown2A0);
            writer.WriteBool(Unknown2A4);
            writer.WriteU64(Unknown2B0);
            writer.WriteU32(Unknown2A8);
            writer.WriteBool(Unknown3F4);
        }
    }
}

// InGamePurchaseBase 0x45 sub 5 (S→C): the client's store with its bundles (rewrite Phase 4 lane L8; written by hand in
// Game/Economy/StoreBundles.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketInGamePurchaseStoreBundles (StoreBundlesBase), 0x45 sub 5, S→C [P layout, field meanings in the records].
    /// Layout: <c>{u32 type, u32 store id, store {u32, u32, u32, str, str} (FUN_14322c6f0), u32 n ×
    /// <see cref="StoreBundleDefinition"/>}</c>. Type 1 is a whole store (the id table's StoreBundlesBase_0x10005; type 2
    /// is 0x20005, not sent). This server sends store 1, the store the client looks products up in (DAT_14526873c,
    /// AddStoreBundle), with the membership row and the Showcase store's Marketplace products at the player's price
    /// (Game/Economy/StoreBundles, at world entry and when the player's prices change).
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseSub.IdStoreBundlesBase_0x5, Direction.ToClient)]
    public sealed class InGamePurchaseStoreBundles : ZoneMessage
    {
        /// <summary>1 = a whole store.</summary>
        public uint Type { get; set; } = 1;

        /// <summary>The store the bundles belong to (the client's store 1).</summary>
        public uint StoreId { get; set; } = 1;

        /// <summary>The store record's first u32 (+0x08: the store id before the read, overwritten by this field) [I].</summary>
        public uint StoreRecordId { get; set; } = 1;

        /// <summary>The store record's u32 at +0x0c [?]; the server always sent 0.</summary>
        public uint Unknown0 { get; set; }

        /// <summary>The store record's u32 at +0x10 [?]; the server always sent 0.</summary>
        public uint Unknown1 { get; set; }

        /// <summary>The store record's string at +0x20 [?]; the server always sent "".</summary>
        public string Unknown2 { get; set; } = "";

        /// <summary>The store record's string at +0x38 [?]; the server always sent "".</summary>
        public string Unknown3 { get; set; } = "";

        public List<StoreBundleDefinition> Bundles { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Type = reader.ReadU32();
            StoreId = reader.ReadU32();
            StoreRecordId = reader.ReadU32();
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadStr();
            Unknown3 = reader.ReadStr();
            Bundles = reader.ReadRecords<StoreBundleDefinition>(StoreBundleDefinition.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Type);
            writer.WriteU32(StoreId);
            writer.WriteU32(StoreRecordId);
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
            writer.WriteStr(Unknown2);
            writer.WriteStr(Unknown3);
            writer.WriteRecords(Bundles);
        }
    }
}

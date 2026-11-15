// InGamePurchaseBase 0x45 sub 0x39 (S→C): the player's own store data (rewrite Phase 4 lane L8; written by hand in
// Game/Economy/Commerce.AccountStore.cs and the commerce service's ClientPackets before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AccountStore, 0x45 sub 0x39 (0.589 0x38), S→C [P] (0.589 reader FUN_143182f10; 0.695 FUN_14322d9d0). Layout:
    /// <c>{u64, bool, u32 n × {u64 creator id, str name} (followings, 0.695 FUN_1432333c0), u32 n purchases
    /// (FUN_143184c70), u32 n × {str, u64}, u64, u64, u64, u32, u32 (FUN_143181d00), u32 n × str (recent searches), u32 n
    /// bundles (FUN_143182020), u32 n × <see cref="CommerceProduct"/>}</c>: the player's own products (the client's list at
    /// manager +0x236e00, where it looks products up by item for Claims.IsClaimListedOnGallery and to edit or remove
    /// them). Purchases and bundles belong to the store side and are always empty: their element layouts are not decoded
    /// (OPEN-LEADS), so this model writes their counts as 0 and refuses a non-zero count on a read. The answer to
    /// CommerceRequestAccountStore 0x37, from the world (Game/Economy/Commerce) or the commerce service.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseCommerceSub.AccountStore, Direction.ToClient)]
    public sealed class InGamePurchaseAccountStore : ZoneMessage
    {
        /// <summary>The leading u64 [?]; the server always sent 0.</summary>
        public ulong Unknown0 { get; set; }

        /// <summary>The bool after it [?]; the server always sent false.</summary>
        public bool Unknown1 { get; set; }

        /// <summary>The creators the player follows.</summary>
        public List<CommerceFollowing> Followings { get; set; } = new();

        /// <summary>The {str, u64} list after the purchases [?]; the server always sent none.</summary>
        public List<CommerceAccountStoreEntry> Unknown2 { get; set; } = new();

        /// <summary>The three u64 after that list [?]; the server always sent 0.</summary>
        public ulong Unknown3 { get; set; }
        public ulong Unknown4 { get; set; }
        public ulong Unknown5 { get; set; }

        /// <summary>The two u32 after them [?]; the server always sent 0.</summary>
        public uint Unknown6 { get; set; }
        public uint Unknown7 { get; set; }

        /// <summary>The recent searches; the server always sent none.</summary>
        public List<string> RecentSearches { get; set; } = new();

        /// <summary>The player's own products, waiting for review or listed.</summary>
        public List<CommerceProduct> Products { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU64();
            Unknown1 = reader.ReadBool();
            Followings = reader.ReadRecords<CommerceFollowing>(CommerceFollowing.MinimumSize);
            NoneUndecoded(reader.ReadU32(), "purchases");
            Unknown2 = reader.ReadRecords<CommerceAccountStoreEntry>(CommerceAccountStoreEntry.MinimumSize);
            Unknown3 = reader.ReadU64();
            Unknown4 = reader.ReadU64();
            Unknown5 = reader.ReadU64();
            Unknown6 = reader.ReadU32();
            Unknown7 = reader.ReadU32();
            RecentSearches = reader.ReadList(r => r.ReadStr(), 4);
            NoneUndecoded(reader.ReadU32(), "bundles");
            Products = reader.ReadRecords<CommerceProduct>(CommerceProduct.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Unknown0);
            writer.WriteBool(Unknown1);
            writer.WriteRecords(Followings);
            writer.WriteU32(0);            // purchases: none (layout FUN_143184c70 not decoded)
            writer.WriteRecords(Unknown2);
            writer.WriteU64(Unknown3);
            writer.WriteU64(Unknown4);
            writer.WriteU64(Unknown5);
            writer.WriteU32(Unknown6);
            writer.WriteU32(Unknown7);
            writer.WriteList(RecentSearches, (w, s) => w.WriteStr(s));
            writer.WriteU32(0);            // bundles: none (layout FUN_143182020 not decoded)
            writer.WriteRecords(Products);
        }

        /// <summary>A list whose element layout is not decoded must be empty.</summary>
        private static void NoneUndecoded(uint count, string what)
        {
            if (count != 0)
                throw new InvalidDataException($"AccountStore with {count} {what}: their layout is not decoded");
        }
    }
}

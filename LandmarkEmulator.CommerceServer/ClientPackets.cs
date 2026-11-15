namespace LandmarkEmulator.CommerceServer
{
    /// <summary>
    /// The client packets the commerce service writes, byte for byte what the in-process code wrote (Game/Economy/Commerce.cs,
    /// Contests.cs, Portraits.cs, Ratings.cs), in the 0.695 client's numbering: the zone hands them to the session,
    /// which sends them as given (docs/protocol.md §1.6; InGamePurchase subs ≥ 0x30 are the 0.589 ones + 1,
    /// trace/0695/coverage-695.md §0x45: 33 renumbered, bodies "same"). Every packet starts with the family's two opcode bytes (the zone's
    /// ZoneOpcodeCodec.GetOpcode reads them back), then the family's sub as the client reads it (u16 for 0x45, u8 for 0xA7,
    /// i16 for 0x98). The contest entry's answer (ClaimsBase 0xF9) is the model ContestService sends itself.
    /// </summary>
    public static class ClientPackets
    {
        // InGamePurchase request subs, 0.695 numbers (as Game/Economy/Commerce.cs; docs/commerce.md; 0.589 number in
        // brackets). The answers are the models of Protocol/Zone/Messages/InGamePurchase.
        public const ushort SubWalletInfoRequest = 0x0B, SubServerStatusRequest = 0x0D, SubAccountInfoRequest = 0x1A,
            SubProductRemove = 0x32 /* 0x31 */, SubProductUpdate = 0x34 /* 0x33 */, SubRequestAccountStore = 0x37 /* 0x36 */,
            SubGetProductForReview = 0x40 /* 0x3F */, SubSubmitProductReview = 0x43 /* 0x42 */,
            SubFollowCreator = 0x35 /* 0x34 */, SubUnFollowCreator = 0x36 /* 0x35 */;

        /// <summary>
        /// WalletInfoResponse 0x0C (<see cref="InGamePurchaseWalletInfoResponse"/>): result 1, balance 0, a zip code on
        /// file — the empty wallet the zone sends while the listing fee is not charged (Commerce.SendWalletInfo).
        /// </summary>
        public static byte[] WalletInfo() => ZoneWire.Encode(new InGamePurchaseWalletInfoResponse());

        /// <summary>
        /// ServerStatusResponse 0x0E {bool} (<see cref="InGamePurchaseServerStatusResponse"/>): true from the service (and
        /// from in-process Game/Economy/Commerce); spec §7: false from the zone while the service is unreachable [I: the
        /// bool read as "the store service is up"].
        /// </summary>
        public static byte[] ServerStatus(bool up) => ZoneWire.Encode(new InGamePurchaseServerStatusResponse { Up = up });

        /// <summary>AccountInfoResponse 0x1B (<see cref="InGamePurchaseAccountInfoResponse"/>): 1, "US", "USD", a zip code, "".</summary>
        public static byte[] AccountInfo() => ZoneWire.Encode(new InGamePurchaseAccountInfoResponse());

        /// <summary>CommerceProductCreateResponse 0x31 {u32 status, ""} (<see cref="InGamePurchaseProductCreateResponse"/>).</summary>
        public static byte[] CreateResponse(uint status) => ZoneWire.Encode(new InGamePurchaseProductCreateResponse { Status = status });

        /// <summary>
        /// AccountStore 0x39 (<see cref="InGamePurchaseAccountStore"/>): the followings, the other store-side lists empty,
        /// then the player's own products (Commerce.SendAccountStore).
        /// </summary>
        public static byte[] AccountStore(IReadOnlyList<ProductRow> mine, string creator, IReadOnlyList<(ulong Id, string Name)> followings = null)
            => ZoneWire.Encode(new InGamePurchaseAccountStore
            {
                Followings = (followings ?? Array.Empty<(ulong, string)>())
                    .Select(f => new CommerceFollowing { Creator = f.Id, Name = f.Name ?? "" }).ToList(),
                Products = mine.Select(p => Product(p, creator)).ToList()
            });

        /// <summary>ReviewProductResponse 0x41 (<see cref="InGamePurchaseReviewProductResponse"/>): a product, then the products waiting.</summary>
        public static byte[] ReviewProduct(ProductRow product, string creator, int waiting)
            => ZoneWire.Encode(new InGamePurchaseReviewProductResponse { Product = Product(product, creator), Waiting = (uint)waiting });

        /// <summary>AddFollowing 0x3A (<see cref="InGamePurchaseAddFollowing"/>): creator, result, creator name (Commerce.Follow).</summary>
        public static byte[] AddFollowing(ulong creator, bool ok, string name)
            => ZoneWire.Encode(new InGamePurchaseAddFollowing { Creator = creator, Ok = ok, Name = name ?? "" });

        /// <summary>RemoveFollowing 0x3B (<see cref="InGamePurchaseRemoveFollowing"/>): creator, result.</summary>
        public static byte[] RemoveFollowing(ulong creator, bool ok)
            => ZoneWire.Encode(new InGamePurchaseRemoveFollowing { Creator = creator, Ok = ok });

        /// <summary>SubmitProductReviewResponse 0x44 {bool} (<see cref="InGamePurchaseSubmitProductReviewResponse"/>).</summary>
        public static byte[] ReviewDone(bool ok) => ZoneWire.Encode(new InGamePurchaseSubmitProductReviewResponse { Ok = ok });

        /// <summary>
        /// A product as the client gets it (<see cref="CommerceProduct"/>), as Commerce.Product: the empty product (id 0)
        /// for none, else the product with one item whose string is a design's TemplateData XML with CreatorName.
        /// </summary>
        public static CommerceProduct Product(ProductRow p, string creator)
            => p == null ? CommerceProduct.Empty()
                : CommerceProduct.Of(p.Id, p.Price, p.Approvals, p.Name, p.Description, p.CreatedAt, p.Status, p.Tags, p.ItemId,
                    p.ItemType, p.ItemType == CommerceStore.ItemDesign ? TemplateDataXml(creator) : "");

        /// <summary>The review window's TemplateData XML (CreatorName as attribute and element, FUN_142b79310's two modes).</summary>
        private static string TemplateDataXml(string creator)
        {
            string name = System.Security.SecurityElement.Escape(creator ?? "");
            return $"<TemplateData CreatorName=\"{name}\"><CreatorName>{name}</CreatorName></TemplateData>";
        }

        /// <summary>
        /// RatingBase VoteReply 0x12 (<see cref="RatingVoteReply"/>, reader FUN_142d02880): u64 voter, string item id (as
        /// the request sent it), bool counted, u64 the item's vote total — the contest vote's answer (Ratings.AddVote,
        /// category "Contests").
        /// </summary>
        public static byte[] VoteReply(ulong voter, string itemId, bool counted, ulong total)
            => ZoneWire.Encode(new RatingVoteReply { Voter = voter, ItemId = itemId ?? "", Counted = counted, Total = total });

        /// <summary>
        /// RequestContestsReply 0x1E (<see cref="RatingRequestContestsReply"/>, FUN_142d09110): u64 player, u32 n × {string
        /// key, string name, u32 id, u32 phase, u64 submissions start, u64 voting start, u64 judging start}
        /// (Contests.SendList).
        /// </summary>
        public static byte[] ContestList(ulong player, IReadOnlyList<ContestRow> contests, Func<ContestRow, uint> phase)
            => ZoneWire.Encode(new RatingRequestContestsReply
            {
                Player = player,
                Contests = contests.Select(c => new RatingContestEntry
                {
                    Key = c.Key, Name = c.Name, Id = c.Id, Phase = phase(c), SubmissionsStart = (ulong)c.SubmissionsStart,
                    VotingStart = (ulong)c.VotingStart, JudgingStart = (ulong)c.JudgingStart
                }).ToList()
            });

        /// <summary>
        /// FotomatBase PlayerImageData (sub 3, <see cref="FotomatPlayerImageData"/>): bytes 98 00, 03 00 (the client's i16
        /// sub), u64 character, string kind, bool, an empty appearance block, u32 n + the PNG, as Game/Characters/Portraits.
        /// </summary>
        public static byte[] PlayerImageData(ulong character, string kind, byte[] png)
            => ZoneWire.Encode(FotomatPlayerImageData.Of(character, kind, png));

        /// <summary>CRC-32 as the client computes it (FUN_142ac1800: the standard table, start ~0, final ~), as Portraits.Crc32.</summary>
        public static uint Crc32(byte[] data)
        {
            uint c = 0xFFFFFFFFu;
            foreach (byte b in data)
                c = crcTable[(c ^ b) & 0xFF] ^ (c >> 8);
            return ~c;
        }

        private static readonly uint[] crcTable = Enumerable.Range(0, 256).Select(n =>
        {
            uint c = (uint)n;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            return c;
        }).ToArray();
    }

    /// <summary>
    /// The gallery tag rules the commerce side needs (copied from the zone's Game/Economy/Gallery.cs, trace/0695/gallery-695.md):
    /// the client's "PlayMode" word (FUN_142d99b70) and the "contest_..." markers Claims.EnterContest puts in a listing's
    /// tags. The three drop-down checks (TagDefinitions.txt) stay in the zone, which has the game tables.
    /// </summary>
    public static class GalleryTags
    {
        public const string PlayModeWord = "PlayMode";
        /// <summary>Contest tag words start with this (Contests.TagPrefix; the client refuses them in site tags).</summary>
        public const string ContestPrefix = "contest_";

        private static string[] Words(string tags)
            => (tags ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        private static bool IsContestTag(string word) => word.StartsWith(ContestPrefix, StringComparison.OrdinalIgnoreCase);

        /// <summary>A tag string without the client's "PlayMode" word and contest markers.</summary>
        public static string CleanTags(string tags)
            => string.Join(' ', Words(tags).Where(w => !string.Equals(w, PlayModeWord, StringComparison.OrdinalIgnoreCase) && !IsContestTag(w)));

        /// <summary>The contest markers of a listing's tags, space-separated ("" for none).</summary>
        public static string ContestTagsOf(string tags) => string.Join(' ', Words(tags).Where(IsContestTag));

        /// <summary><paramref name="tags"/> (markers dropped) with <paramref name="contestTags"/> appended (null = none).</summary>
        public static string WithContestTags(string tags, string contestTags)
        {
            var words = Words(tags).Where(w => !IsContestTag(w)).ToList();
            foreach (string marker in Words(contestTags))
                if (IsContestTag(marker) && !words.Contains(marker, StringComparer.OrdinalIgnoreCase))
                    words.Add(marker);
            return string.Join(' ', words);
        }
    }
}

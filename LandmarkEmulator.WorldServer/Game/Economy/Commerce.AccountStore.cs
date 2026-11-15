// Commerce.AccountStore.cs: part of the partial class Commerce (main file: Commerce.cs).
//
// The player's own store data: AccountStore (followed creators and the player's waiting or listed products), and
// following / unfollowing a creator (FollowCreator / UnFollowCreator, answered with AddFollowing / RemoveFollowing).

namespace LandmarkEmulator.WorldServer.Game.Economy
{
    public static partial class Commerce
    {
        /// <summary>
        /// AccountStore 0x39 (0.589 0x38, reader FUN_143182f10; 0.695 FUN_14322d9d0): {u64, bool, u32 n × {u64 creator id, string name} (followings,
        /// 0.695 FUN_1432333c0), u32 n purchases
        /// (FUN_143184c70), u32 n {string, u64}, u64, u64, u64, u32, u32} (FUN_143181d00), u32 n strings (recent
        /// searches), u32 n bundles (FUN_143182020), u32 n × Product (the player's own: the client's list at manager
        /// +0x236e00). Purchases and bundles belong to the store side and are empty; the followings are the player's
        /// (<see cref="Follow"/>). The player's products
        /// waiting for review or listed; rejected and removed ones are left out (the client would take them for live
        /// ones: it only skips Status -1).
        /// </summary>
        public static void SendAccountStore(Player session)
        {
            string creator = session.CharacterName ?? "";
            ulong owner = session.PlayerGuid;
            // The two reads on a pool thread, the answer on the world thread (review 2026-10-18 #8). Nothing is answered when
            // they fail: the client asks again (as for an unreachable commerce service).
            InBackground<(List<PlayerStudioProductModel> Products, List<(ulong, string)> Followed)>(session, "account store", () =>
            {
                List<PlayerStudioProductModel> products;
                // D1 keeps only the gallery pages and the two collision checks per world (CharacterContext.GalleryWorldId): the account store lists the owner's products of every world.
                using (var context = Db.Characters.NewContext())
                    products = context.PlayerStudioProduct.IgnoreQueryFilters().AsNoTracking().Where(p => p.OwnerGuid == owner
                        && (p.Status == Pending || p.Status == Listed)).OrderBy(p => p.Id).ToList();
                return (products, ShowcaseFollow.Creators(owner));
            }, default, result =>
            {
                if (result.Products != null)
                    SendAccountStore(session, creator, result.Products, result.Followed);
            });
        }

        private static void SendAccountStore(Player session, string creator, List<PlayerStudioProductModel> mine,
            List<(ulong Id, string Name)> followed)
        {
            // The followings, the store-side lists empty, then the player's products (InGamePurchaseAccountStore).
            session.Send(new InGamePurchaseAccountStore
            {
                Followings = followed.Select(f => new CommerceFollowing { Creator = f.Id, Name = f.Name ?? "" }).ToList(),
                Products = mine.Select(p => Product(p, creator)).ToList()
            });
        }

        /// <summary>
        /// Following a Player Studio creator (agent-leads-sweep.md L123) [P layouts]: the Lua natives
        /// InGamePurchaseStoreScreen.FollowCreator / UnFollowCreator (FUN_1435e9df0 / FUN_1435e9e70, luabind_695) send
        /// FollowCreator (0x35, 0.589 0x34; FUN_14324d270, only when the creator is not followed yet) /
        /// UnFollowCreator (0x36, 0.589 0x35; FUN_1432706c0, only when followed) {u64 creator id} on channel 1 (writers
        /// FUN_1432347f0 / FUN_143235af0: FUN_14322b8a0 header, FUN_142c02460 u64 +0x18). The answers:
        /// <list type="bullet">
        /// <item>AddFollowing (0x3A, 0.589 0x39; reader FUN_14322da80, handler part_0093 ~7340): u64 FollowingId, bool
        /// result, string FollowingName — on success the client adds the creator to its following map (manager +0x232c88,
        /// FUN_143af9160), refreshes the store screen (FUN_14370e410) and calls Lua OnCommerceAccountAddFollowing;</item>
        /// <item>RemoveFollowing (0x3B, 0.589 0x3A; reader FUN_14322de50, handler part_0093 ~8005): u64 FollowingId,
        /// bool result — on success the creator leaves the map (FUN_143afb930).</item>
        /// </list>
        /// The creator id is what the store screen passes (no shipped script calls the natives, so its source is not
        /// traced; the character guid of a product's owner is the server's creator id [I]); the name is that character's.
        /// The list goes back to the client in AccountStore (followings: u32 n × {u64 id, string name}, FUN_1432333c0).
        /// In-process the list is kept in the character database (<see cref="ShowcaseFollow"/>, table showcase_follow,
        /// since 2026-10-18; before, in memory until the restart), shared with the Showcase page's Following tab and read by
        /// the daily following digest; the commerce service keeps its own (its following table).
        /// </summary>
        public const ushort SubFollowCreator = 0x35, SubUnFollowCreator = 0x36;

        /// <summary>
        /// FollowCreator (<paramref name="follow"/>) / UnFollowCreator for this creator id; a body too short for it is
        /// dropped before (InGamePurchaseFollowCreator / InGamePurchaseUnFollowCreator, lenient).
        /// </summary>
        public static void Follow(Player session, bool follow, ulong creator)
        {
            ulong follower = session.PlayerGuid;
            // The database work (2-3 queries) on a pool thread, the answer on the world thread (review 2026-10-18 #8: a
            // client sending these in a loop held up the world tick). A failure answers "not done".
            if (follow)
                InBackground<(bool Ok, string Name)>(session, "follow", () =>
                {
                    string name = creator == 0 ? "" : Db.Characters.GetCharacterById(creator).GetAwaiter().GetResult()?.Name ?? "";
                    bool ok = creator != 0 && creator != follower && ShowcaseFollow.AddCreator(follower, creator, name).Ok;
                    return (ok, name);
                }, (false, ""), result =>
                {
                    session.Send(new InGamePurchaseAddFollowing { Creator = creator, Ok = result.Ok, Name = result.Name });
                    log.Info($"{session.CharacterName} follows creator {creator} ({result.Name}): {result.Ok}.");
                });
            else
                InBackground(session, "unfollow", () => ShowcaseFollow.RemoveCreator(follower, creator), false, ok =>
                {
                    session.Send(new InGamePurchaseRemoveFollowing { Creator = creator, Ok = ok });
                    log.Info($"{session.CharacterName} stops following creator {creator}: {ok}.");
                });
        }
    }
}

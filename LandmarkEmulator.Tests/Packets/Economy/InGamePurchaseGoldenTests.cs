// InGamePurchaseGoldenTests.cs: the request and send-site goldens of the InGamePurchase family (InGamePurchaseBase
// 0x45, u16 sub, both directions), recorded on the code before the family got its models (rewrite Phase 4 lane L8,
// commit A of the per-family recipe, docs/packets/recipe.md).

using CommercePackets = LandmarkEmulator.CommerceServer.ClientPackets;
using LandmarkEmulator.CommerceServer;

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/InGamePurchase/</c>, three groups:
    /// <list type="bullet">
    ///   <item><c>World-Request-&lt;case&gt;.hex</c>: what the player is sent for each InGamePurchase request fed through
    ///     the receive path with the in-process commerce back end (the empty character database stand-in,
    ///     <see cref="PlayerGoldenDatabase"/>): wallet, server status, account info, ProductCreate and 0.695's
    ///     TemplateProductCreate (item not found, price too low, unreadable), ProductRemove, ProductUpdate (with and
    ///     without the contest bytes), follow / unfollow, account store, map search, product for review, review vote,
    ///     IsTemplateValid, ModifyScreenshots, the SpiceWebAuthUrl telemetry sub, PointOfNeed type 0, an unhandled sub
    ///     and a body with no sub. Answers that run on a pool thread are waited for, as the sweep does.</item>
    ///   <item><c>World-Send-&lt;case&gt;.hex</c>: the world's send sites called directly: CommerceConfiguration and the
    ///     wallet with the listing fee off and on, CreateResponse codes, the refused review answers, an AccountStore with
    ///     followings and both product kinds, the store bundles of store 1, and what the commerce client sends while the
    ///     service is unreachable (<see cref="RemoteCommerceService"/>).</item>
    ///   <item><c>Commerce-Builders.hex</c>: every InGamePurchase packet the commerce service's
    ///     <see cref="CommercePackets"/> builds, whole packets.</item>
    /// </list>
    /// </summary>
    public sealed class InGamePurchaseGoldenTests
    {
        private const ulong Guid = 0x7D80_0401;
        private const uint Product = Unlockers.FantasyParlorPack;

        private static byte[] Packet(ushort sub, params byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.InGamePurchaseBase, BitConverter.GetBytes(sub).Concat(body).ToArray());

        private static byte[] Packet(ushort sub, Action<GamePacketWriter> write) => Packet(sub, Wire.Write(write));

        /// <summary>A ProductCreate body (Commerce.CheckProduct): price, two u32, three strings, n items, gallery byte, headline.</summary>
        private static byte[] Create(uint price, ulong item, uint type, bool gallery, string name = "My Design")
            => Wire.Write(w =>
            {
                w.Write(price); w.Write(0u); w.Write(0u);
                w.Write(name); w.Write("A thing"); w.Write("tag");
                w.Write(1u);
                w.Write(item); w.Write(type); w.Write(1u); w.Write(0ul); w.Write((byte)0); w.Write("");
                w.Write((byte)(gallery ? 1 : 0));
                w.Write("Headline");
                w.Write(0u);
            });

        /// <summary>A ProductCreate body read as the dispatcher reads it (the model the commerce back end is handed).</summary>
        private static InGamePurchaseProductCreate ProductCreate(byte[] body)
        {
            Assert.True(ZoneMessage.TryRead(body, out InGamePurchaseProductCreate create));
            return create;
        }

        public static IEnumerable<object[]> Requests => new[]
        {
            "Wallet", "ServerStatus", "AccountInfo", "CreateNotFound", "CreateSiteNotFound", "CreatePriceLow", "CreateNoName",
            "CreateShort", "TemplateCreate", "Remove", "RemoveShort", "Update", "UpdateNoContestBytes", "UpdateShort", "Follow",
            "FollowSelf", "FollowShort", "Unfollow", "AccountStore", "Search", "SearchLong", "SearchEmpty", "ReviewOffer",
            "ReviewVote", "ReviewVoteShort", "TemplateValid", "TemplateValidShort", "Screenshots", "Spice", "PointOfNeedOther",
            "Unknown", "NoSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            // The market / gallery cache and the claims a request reads are loaded on first use and are not part of the
            // test reset: their start state is put back afterwards.
            using var state = new DefinitionsStaticState(typeof(Commerce), typeof(Claims));
            using var world = new FakeWorld(c => c.PlayerStudioListingFee = false, deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Guid, "Creator");
            string longQuery = new string('q', 120);
            void Fed(byte[] wire) => FakeWorld.Feed(player, wire);
            void Unchecked(byte[] wire) => FakeWorld.FeedUnchecked(player, wire);
            switch (name)
            {
                case "Wallet": Fed(Packet(0x0B)); break;
                case "ServerStatus": Fed(Packet(0x0D)); break;
                case "AccountInfo": Fed(Packet(0x1A)); break;
                case "CreateNotFound": Fed(Packet(0x2F, Create(100, 77, 2, false))); break;
                case "CreateSiteNotFound": Fed(Packet(0x2F, Create(0, 4242, 3, true))); break;
                case "CreatePriceLow": Fed(Packet(0x2F, Create(5, 77, 2, false))); break;
                case "CreateNoName": Fed(Packet(0x2F, Create(100, 77, 2, false, ""))); break;
                case "CreateShort": Unchecked(Packet(0x2F, 100, 0, 0, 0)); break;
                case "TemplateCreate": Fed(Packet(0x30, Create(100, 77, 2, false))); break;
                case "Remove": Fed(Packet(0x32, BitConverter.GetBytes(55ul))); break;
                case "RemoveShort": Unchecked(Packet(0x32, 1, 2, 3)); break;
                case "Update":
                    Fed(Packet(0x34, w =>
                    {
                        w.Write(55ul); w.Write("Name"); w.Write("Desc"); w.Write(200u); w.Write("contest_one");
                        w.Write((byte)0); w.Write((byte)1); w.Write((byte)0); w.Write((byte)0); w.Write((byte)0);
                        w.Write(0ul); w.Write(0ul); w.Write("1"); w.Write("");
                    }));
                    break;
                case "UpdateNoContestBytes":
                    Fed(Packet(0x34, w => { w.Write(55ul); w.Write("Name"); w.Write("Desc"); w.Write(200u); w.Write("tags"); }));
                    break;
                case "UpdateShort": Unchecked(Packet(0x34, w => { w.Write(55ul); w.Write("Name"); })); break;
                case "Follow": Fed(Packet(0x35, BitConverter.GetBytes(0x7D80_0999ul))); break;
                case "FollowSelf": Fed(Packet(0x35, BitConverter.GetBytes(Guid))); break;
                case "FollowShort": Unchecked(Packet(0x35, 1, 2)); break;
                case "Unfollow": Fed(Packet(0x36, BitConverter.GetBytes(0x7D80_0999ul))); break;
                case "AccountStore": Fed(Packet(0x37)); break;
                case "Search": Fed(Packet(0x3E, w => { w.Write("castle tower"); w.Write(1u); })); break;
                case "SearchLong": Fed(Packet(0x3E, w => { w.Write(longQuery); w.Write(1u); })); break;
                case "SearchEmpty": Unchecked(Packet(0x3E)); break;
                case "ReviewOffer": Fed(Packet(0x40)); break;
                case "ReviewVote": Fed(Packet(0x43, w => { w.Write(55ul); w.Write(1u); })); break;
                case "ReviewVoteShort": Unchecked(Packet(0x43, 1, 2, 3)); break;
                case "TemplateValid": Fed(Packet(0x4D, w => { w.Write(77ul); w.Write(1u); w.Write(78ul); })); break;
                case "TemplateValidShort": Unchecked(Packet(0x4D, 1, 2)); break;
                case "Screenshots": Fed(Packet(0x4A, w => { w.Write(1u); w.Write(0u); w.Write(4242ul); w.Write(9ul); w.Write(0u); })); break;
                case "Spice": Unchecked(Packet(0x2A, w => w.Write("x"))); break;
                case "PointOfNeedOther": Unchecked(Packet(0x47, w => { w.Write(0u); w.Write((byte)0); w.Write(3u); })); break;
                case "Unknown": Unchecked(Packet(0x05, 1, 2, 3)); break;
                case "NoSub": Unchecked(ZoneWire.Of(ZoneMessageOpcode.InGamePurchaseBase, new byte[] { 0x0B })); break;
            }
            SweepRecorder.SettleBackgroundWork(player);
            Golden.MatchPackets($"Packets/InGamePurchase/World-Request-{name}", FakeWorld.Drain(player),
                "InGamePurchaseBase 0x45 fed through the receive path, in-process commerce (InGamePurchaseGoldenTests).");
        }

        public static IEnumerable<object[]> Sends => new[]
        {
            "Configuration", "Wallet", "CreateResponse", "RefuseReview", "AccountStore", "StoreBundles", "RemoteUnreachable",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Sends))]
        public void World_Send_MatchesTheGolden(string name)
        {
            using var state = new DefinitionsStaticState(typeof(Commerce), typeof(Claims), typeof(Store), typeof(StoreBundles));
            var packets = new List<byte[]>();
            foreach (bool fee in new[] { false, true })
            {
                using var world = new FakeWorld(c => c.PlayerStudioListingFee = fee, deterministic: true);
                using IDisposable database = PlayerGoldenDatabase.Use();
                world.Define(new ItemDefinitionManager.ItemDefinition { Id = Product, NameId = 571000, DescriptionId = 571001, ImageSetId = 12, MaxStack = 1 });
                world.Define(new ItemDefinitionManager.ItemDefinition { Id = Inventory.CurrencyItem, MaxStack = 1_000_000 });
                WorldSession player = world.Session(Guid, "Creator", FakeWorld.Item(Inventory.CurrencyItem, 600, Inventory.CurrencyContainer, 0));
                switch (name)
                {
                    case "Configuration": Commerce.SendConfiguration(player.Player); break;
                    case "Wallet":
                        Commerce.SendWalletInfo(player.Player);
                        Commerce.WalletChanged(player.Player);
                        break;
                    case "CreateResponse":
                        if (fee)
                            continue;
                        Commerce.SendCreateResponse(player.Player, 1, "");
                        Commerce.SendCreateResponse(player.Player, 0xF, null);
                        Commerce.SendCreateResponse(player.Player, 0, "text");
                        break;
                    case "RefuseReview":
                        if (fee)
                            continue;
                        Commerce.RefuseReview(player.Player, Commerce.SubSubmitProductReview);
                        Commerce.RefuseReview(player.Player, Commerce.SubGetProductForReview);
                        break;
                    case "AccountStore":
                        if (fee)
                            continue;
                        AccountStore(player, "Maker", new List<PlayerStudioProductModel>
                        {
                            new() { Id = 31, OwnerGuid = Guid, TemplateId = 77, ItemType = Commerce.ItemDesign, Name = "Chair", Description = "Wooden",
                                Tags = "seat", Price = 120, Status = Commerce.Pending, Approvals = 2, CreatedAt = new DateTime(2016, 6, 4, 12, 0, 0) },
                            new() { Id = 32, OwnerGuid = Guid, TemplateId = 4242, ItemType = Commerce.ItemClaim, Name = "Keep", Description = null,
                                Tags = null, Price = 0, Status = Commerce.Listed, CreatedAt = new DateTime(2016, 6, 5, 0, 0, 0) },
                        }, new List<(ulong, string)> { (0x7D80_0999, "Builder"), (5, null) });
                        AccountStore(player, "<A&B>", new List<PlayerStudioProductModel>(), new List<(ulong, string)>());
                        break;
                    case "StoreBundles":
                        if (fee)
                            continue;
                        Store.CatalogueForTests = new List<Store.Item>
                        {
                            new(Store.MembershipStoreId, "Membership", "", 0, "Membership", "", 1500),
                            new(Product, "Fantasy Parlor Pack", "", 0, "Cosmetics", "Crimson Parlor", 499),
                        };
                        StoreBundles.Send(player.Player);
                        StoreBundles.Refresh(player.Player);
                        break;
                    case "RemoteUnreachable":
                        if (fee)
                            continue;
                        var remote = new RemoteCommerceService("127.0.0.1:1", 1);
                        remote.ServerStatus(player.Player, new InGamePurchaseServerStatusRequest());
                        remote.AccountInfo(player.Player, new InGamePurchaseAccountInfoRequest());
                        remote.WalletInfo(player.Player);
                        remote.ProductCreate(player.Player, ProductCreate(Create(5, 77, 2, false)));
                        remote.ProductCreate(player.Player, ProductCreate(Create(100, 77, 2, false)));
                        break;
                }
                SweepRecorder.SettleBackgroundWork(player);
                packets.AddRange(FakeWorld.Drain(player));
            }
            Golden.MatchPackets($"Packets/InGamePurchase/World-Send-{name}", packets,
                "InGamePurchaseBase 0x45 world send sites called directly; listing fee off, then on where it matters (InGamePurchaseGoldenTests).");
        }

        /// <summary>Commerce.SendAccountStore's builder (private; its signature may change when the family moves).</summary>
        private static void AccountStore(WorldSession player, string creator, List<PlayerStudioProductModel> mine, List<(ulong Id, string Name)> followed)
            => Private.Call(typeof(Commerce), "SendAccountStore", player, creator, mine, followed);

        [Fact]
        public void Commerce_Builders_MatchTheGolden()
        {
            var design = new ProductRow
            {
                Id = 31, ItemId = 77, ItemType = CommerceStore.ItemDesign, Name = "Chair", Description = "Wooden", Tags = "seat", Price = 120,
                Approvals = 2, Status = CommerceStore.Pending, CreatedAt = new DateTime(2016, 6, 4, 12, 0, 0)
            };
            var site = new ProductRow
            {
                Id = 32, ItemId = 4242, ItemType = CommerceStore.ItemClaim, Name = "Keep", Status = CommerceStore.Listed,
                CreatedAt = new DateTime(2016, 6, 5, 0, 0, 0)
            };
            var packets = new List<byte[]>
            {
                CommercePackets.WalletInfo(),
                CommercePackets.ServerStatus(true),
                CommercePackets.ServerStatus(false),
                CommercePackets.AccountInfo(),
                CommercePackets.CreateResponse(1),
                CommercePackets.CreateResponse(0xF),
                CommercePackets.AccountStore(new[] { design, site }, "Maker", new[] { (0x7D80_0999ul, "Builder"), (5ul, (string)null) }),
                CommercePackets.AccountStore(Array.Empty<ProductRow>(), "<A&B>"),
                CommercePackets.ReviewProduct(null, "", 0),
                CommercePackets.ReviewProduct(design, "Maker", 3),
                CommercePackets.AddFollowing(0x7D80_0999, true, "Builder"),
                CommercePackets.AddFollowing(5, false, null),
                CommercePackets.RemoveFollowing(0x7D80_0999, true),
                CommercePackets.ReviewDone(true),
                CommercePackets.ReviewDone(false),
            };
            Golden.MatchPackets("Packets/InGamePurchase/Commerce-Builders", packets,
                "InGamePurchaseBase 0x45 packets the commerce service builds (CommerceServer ClientPackets), whole packets (InGamePurchaseGoldenTests).");
        }
    }
}

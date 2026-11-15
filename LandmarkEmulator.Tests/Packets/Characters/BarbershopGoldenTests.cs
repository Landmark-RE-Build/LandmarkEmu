// BarbershopGoldenTests.cs: the request goldens of the Crimson Parlor's packets, CharacterCustomizationBase 0x11C subs 1
// PlayerSet and 3 EquippedAttachmentRequest (C→S) with their answers, sub 4 EquippedAttachmentReply and PlayerUpdate
// 0x26 sub 0x1B CustomizationChange (S→C), recorded on the code before the subs moved onto their models (rewrite Phase 4
// lane L10, commit A of the per-family recipe, docs/packets/recipe.md). The Shop cases run the Parlor on synthetic client
// tables (Data/ClientTables/L10/Parlor) so a purchase gets as far as its answer.

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// CharacterCustomizationBase 0x11C fed through the receive path (Game.Characters.Barbershop): each
    /// <c>Golden/Packets/CharacterCustomization/L10-World-Request-&lt;case&gt;.hex</c> holds what the buyer is sent, and
    /// <c>L10-World-Request-&lt;case&gt;-Observer.hex</c> what another player on the landscape is sent. Cases: the Parlor's
    /// attachment request (with an empty and an over-long body too) for a player wearing one item; PlayerSet for the
    /// buyer (a 0.589-style body without race and gender, and a 0.695 one with them and the base actor), for another
    /// character, with too many slots, short, empty; a sub the server does not handle.
    /// </summary>
    public sealed class BarbershopGoldenTests
    {
        private const ulong BuyerGuid = 0x7D80_0601, ObserverGuid = 0x7D80_0602;
        private const uint Hat = 0x7D_0601;

        public static IEnumerable<object[]> Requests => new[]
        {
            "Attachments", "AttachmentsEmpty", "AttachmentsTrailing", "PlayerSet", "PlayerSet695", "PlayerSetOther",
            "PlayerSetTooManySlots", "PlayerSetShort", "PlayerSetEmpty", "OtherSub",
        }.Select(c => new object[] { c });

        private static byte[] Wire(byte sub, byte[] body) => new byte[] { 0x1C, 0x01, sub }.Concat(body).ToArray();

        private static byte[] Look(ulong guid, uint slots, bool body695)
        {
            var w = new GamePacketWriter();
            w.Write(1u);
            w.Write(guid);
            w.Write(slots);
            for (uint i = 0; i < Math.Min(slots, 3u); i++)
            {
                w.Write(i + 1);                     // slot
                w.Write(100 + i);                   // option
                w.Write(0x200u + i);                // tint
            }
            w.Write(0x30u);                         // skin tint
            if (body695)
            {
                w.Write("");
                w.Write(0u);                        // race (the character's own: 0 in the test world)
                w.Write(0u);                        // gender
                w.Write(77u);                       // 0.695: new base actor
                w.Write(0u);
            }
            return w.ToArray();
        }

        public static IEnumerable<object[]> ShopRequests => new[]
        {
            "Attachments", "Buy", "Broke", "Locked", "Same", "Body", "NoPreset",
        }.Select(c => new object[] { c });

        private const uint Sword = 0x7D_0602;

        /// <summary>A PlayerSet body for <paramref name="guid"/> with these slots; race and gender (0.695) when given.</summary>
        private static byte[] Set(ulong guid, (uint Slot, uint Option, uint Tint)[] slots, uint skin, (uint Race, uint Gender)? body)
        {
            var w = new GamePacketWriter();
            w.Write(1u);
            w.Write(guid);
            w.Write((uint)slots.Length);
            foreach (var (slot, option, tint) in slots)
            {
                w.Write(slot);
                w.Write(option);
                w.Write(tint);
            }
            w.Write(skin);
            if (body is var (race, gender))
            {
                w.Write("");
                w.Write(race);
                w.Write(gender);
                w.Write(77u);                       // 0.695: new base actor
                w.Write(0u);
            }
            return w.ToArray();
        }

        /// <summary>
        /// The Parlor on synthetic client tables (Data/ClientTables/L10/Parlor: slot costs, multipliers, an equality, the
        /// options with one locked, a race 2 preset): a race 1 / gender 1 buyer wearing a sword, with a look of slot 1
        /// (option 100, tint 0x2FF), slot 2 (option 50, tint 0x201), skin 0x30 and (but for Broke) 100 Lumens. Cases: the
        /// attachment request; a paid change (25 Lumens: a tint at double price and an option at half again), the same
        /// without the Lumens, a locked option, an option that counts as the worn one (free), a race change to the race 2
        /// preset's option (30 Lumens), and a race with no preset. Golden files
        /// <c>Golden/Packets/CharacterCustomization/L10-World-Shop-&lt;case&gt;[-Observer].hex</c>.
        /// </summary>
        [Theory]
        [MemberData(nameof(ShopRequests))]
        public void World_Shop_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            // The Parlor's and the unlockers' cached tables load from the fixture folder here and go back afterwards.
            using var statics = new DefinitionsStaticState(typeof(Barbershop), typeof(Unlockers));
            foreach (string field in new[] { "costs", "multipliers", "equalities", "presets" })
                typeof(Barbershop).GetField(field, BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, null);
            foreach (string field in new[] { "options", "grants" })
                typeof(Unlockers).GetField(field, BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, null);
            IConfiguration configuration = SharedConfiguration.ConfigurationForTests;
            SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = Path.Combine(ClientTableFixtures.Folder("L10"), "Parlor") })
                .Build();
            // A refusal re-introduces the buyer (LightweightToFullPc asks for the guild tag), which loads the guild list
            // from the test database once; it goes back to unloaded afterwards, so later tests see it as before.
            object guilds = LandmarkEmulator.WorldServer.Game.Social.Guilds.GuildsForTests;
            GameTableManager tables = GameTableManager.Instance;
            GameTable<ProfileDefinitionEntry> profiles = tables.ProfileDefinitions;
            FakeWorld.SetProperty(tables, "ProfileDefinitions", PlayerGoldenWorld.Table(new ProfileDefinitionEntry { Id = 50, MaleModelId = 0x7D51, FemaleModelId = 0x7D52 }));
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Sword, EquipSlotId = 2, MaxStack = 1, ModelFile = "Wield_Sword_Test.adr",
                TintAlias = "Tint_Test", AmbientEffect = 7 });
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Inventory.CurrencyItem, MaxStack = 1_000_000 });
            var items = new List<CharacterItemModel> { FakeWorld.Item(Sword, 1, Inventory.EquippedContainer, 2), FakeWorld.Item(3253) };
            if (name != "Broke")
                items.Add(FakeWorld.Item(Inventory.CurrencyItem, 100, Inventory.CurrencyContainer, 0));
            WorldSession buyer = world.Session(BuyerGuid, "Buyer", items.ToArray());
            buyer.CharacterForTests.Race = 1;
            buyer.CharacterForTests.Gender = 1;
            buyer.Player.SetAppearance(new[] { (1u, 100u, 0x2FFu), (2u, 50u, 0x201u) }, 0x30);
            WorldSession observer = world.Session(ObserverGuid, "Observer");
            PlayerManager.PlayersForTests.Add(buyer.Player);
            PlayerManager.PlayersForTests.Add(observer.Player);
            try
            {
                FakeWorld.Drain(buyer);
                FakeWorld.Drain(observer);
                (uint, uint, uint)[] paid = { (1, 100, 0x200), (2, 101, 0x201) };
                byte[] wire = name switch
                {
                    "Attachments" => Wire(3, BitConverter.GetBytes(ulong.MaxValue)),
                    "Buy" or "Broke" => Wire(1, Set(BuyerGuid, paid, 0x30, (1, 1))),
                    "Locked" => Wire(1, Set(BuyerGuid, new (uint, uint, uint)[] { (1, 100, 0x2FF), (2, 102, 0x201) }, 0x30, (1, 1))),
                    "Same" => Wire(1, Set(BuyerGuid, new (uint, uint, uint)[] { (1, 100, 0x2FF), (2, 103, 0x201) }, 0x30, null)),
                    "Body" => Wire(1, Set(BuyerGuid, new (uint, uint, uint)[] { (1, 100, 0x2FF), (2, 104, 0x201) }, 0x30, (2, 1))),
                    _ => Wire(1, Set(BuyerGuid, paid, 0x30, (3, 1))),
                };
                FakeWorld.FeedUnchecked(buyer, wire);
                Golden.MatchPackets($"Packets/CharacterCustomization/L10-World-Shop-{name}", FakeWorld.Drain(buyer),
                    "CharacterCustomizationBase 0x11C at the Parlor on synthetic tables: what the buyer is sent (BarbershopGoldenTests).");
                Golden.MatchPackets($"Packets/CharacterCustomization/L10-World-Shop-{name}-Observer", FakeWorld.Drain(observer),
                    "The same request: what another player on the landscape is sent (BarbershopGoldenTests).");
            }
            finally
            {
                PlayerManager.PlayersForTests.Remove(buyer.Player);
                PlayerManager.PlayersForTests.Remove(observer.Player);
                FakeWorld.SetProperty(tables, "ProfileDefinitions", profiles);
                LandmarkEmulator.WorldServer.Game.Social.Guilds.GuildsForTests = guilds;
                SharedConfiguration.ConfigurationForTests = configuration;
            }
        }

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Hat, EquipSlotId = 1, MaxStack = 1, ModelFile = "Hat_Straw_01.adr" });
            WorldSession buyer = world.Session(BuyerGuid, "Buyer",
                FakeWorld.Item(Hat, 1, LandmarkEmulator.WorldServer.Game.Inventory.Inventory.EquippedContainer, 1), FakeWorld.Item(3253));
            WorldSession observer = world.Session(ObserverGuid, "Observer");
            PlayerManager.PlayersForTests.Add(buyer.Player);
            PlayerManager.PlayersForTests.Add(observer.Player);
            try
            {
                byte[] wire = name switch
                {
                    "Attachments" => Wire(3, BitConverter.GetBytes(ulong.MaxValue)),
                    "AttachmentsEmpty" => Wire(3, Array.Empty<byte>()),
                    "AttachmentsTrailing" => Wire(3, BitConverter.GetBytes(ulong.MaxValue).Concat(new byte[] { 0xEE, 0xEE }).ToArray()),
                    "PlayerSet" => Wire(1, Look(BuyerGuid, 2, false)),
                    "PlayerSet695" => Wire(1, Look(BuyerGuid, 3, true)),
                    "PlayerSetOther" => Wire(1, Look(ObserverGuid, 2, false)),
                    "PlayerSetTooManySlots" => Wire(1, Look(BuyerGuid, 17, false)),
                    "PlayerSetShort" => Wire(1, Look(BuyerGuid, 2, false)[..20]),
                    "PlayerSetEmpty" => Wire(1, Array.Empty<byte>()),
                    _ => Wire(5, new byte[] { 0x01, 0x02 }),
                };
                FakeWorld.FeedUnchecked(buyer, wire);
                Golden.MatchPackets($"Packets/CharacterCustomization/L10-World-Request-{name}", FakeWorld.Drain(buyer),
                    "CharacterCustomizationBase 0x11C fed through the receive path: what the buyer is sent (BarbershopGoldenTests).");
                Golden.MatchPackets($"Packets/CharacterCustomization/L10-World-Request-{name}-Observer", FakeWorld.Drain(observer),
                    "The same request: what another player on the landscape is sent (BarbershopGoldenTests).");
            }
            finally
            {
                PlayerManager.PlayersForTests.Remove(buyer.Player);
                PlayerManager.PlayersForTests.Remove(observer.Player);
            }
        }
    }
}

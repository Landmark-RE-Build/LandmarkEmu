namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Goldens for the packet bodies whose models used to call game code (rewrite step W0.3, docs/refactor-plan.md
    /// "Packet models": a model holds plain data; the game module maps its state into it). Recorded on the code before
    /// the mapping moved, so the move is proven byte for byte. The other three such models are pinned by the Player
    /// goldens already: the own character stats (ClientUpdate UpdateStat) in the login burst, the stats of
    /// LightweightToFullPc in <c>Golden/Player/LightweightToFullPc</c>, SendSelfToClient in <c>Golden/Player/SendSelf</c>.
    ///
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/Ability/CasterInfo-&lt;ability&gt;.hex</c>: the caster-info reply of each movement
    ///     ability with its client-run movement effects (<c>MovementEffects.Describe</c>), and one without.</item>
    ///   <item><c>Golden/Packets/Inventory/ItemTooltip-&lt;case&gt;.hex</c>: the Inventory 0x12 ItemTooltipReply body for
    ///     definitions that reach each game lookup it makes: categories, the NoTrade / UniqueEquip flags, a gathering
    ///     tool's display stats, a weapon kit's keywords, a pet figurine's keyword; instance and definition tooltips.</item>
    /// </list>
    /// </summary>
    public sealed partial class ModelMappingGoldenTests
    {
        /// <summary>The abilities MovementEffects describes (its rules table), plus 1, which has no movement effect.</summary>
        public static IEnumerable<object[]> CasterInfoAbilities
            => new uint[] { 1, 320, 321, 322, 326, 327, 328, 542 }.Select(a => new object[] { a });

        [Theory]
        [MemberData(nameof(CasterInfoAbilities))]
        public void CasterInfoReply_WithMovementEffects_MatchesTheGolden(uint ability)
        {
            using var world = new FakeWorld(c => c.MovementEffects = true, deterministic: true);
            var reply = new AbilityCasterInfoReply { AbilityId = ability };
            MovementEffects.Describe(reply);
            Golden.Match($"Packets/Ability/CasterInfo-{ability}", Wire.Write(reply),
                $"AbilityCasterInfoReply body of ability {ability} after MovementEffects.Describe (ModelMappingGoldenTests).");
        }

        public static IEnumerable<object[]> TooltipCases
            => new[] { "Plain", "Categories", "Flags", "Tool", "Weapon", "Figurine" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(TooltipCases))]
        public void ItemTooltipReply_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            // The stat names come from a client table (StatNames, CalculatedStatDefinitions.txt): an empty game data
            // folder, so every name text is 0 whatever ran before (the client's files are never in the tests).
            string folder = Path.Combine(AppContext.BaseDirectory, "ModelMappingGameData");
            Directory.CreateDirectory(folder);
            IConfiguration before = SharedConfiguration.ConfigurationForTests;
            SharedConfiguration.ConfigurationForTests = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string> { ["GameDataPath"] = folder }).Build();
            try
            {
                MatchTooltips(name);
            }
            finally
            {
                SharedConfiguration.ConfigurationForTests = before;
            }
        }

        private static void MatchTooltips(string name)
        {
            ItemTooltip definition = ItemTooltips.Of(TooltipDefinition(name));
            Golden.Match($"Packets/Inventory/ItemTooltip-{name}-Instance",
                TooltipReplyBody(false, true, definition, 0x1122334455667788ul, 1_800_000_000ul),
                $"Inventory 0x12 ItemTooltipReply body, {name} case: instance tooltip, full, with a fraud timer (ModelMappingGoldenTests).");
            Golden.Match($"Packets/Inventory/ItemTooltip-{name}-Definition",
                TooltipReplyBody(true, true, definition, 0, 1_800_000_000ul),
                $"Inventory 0x12 ItemTooltipReply body, {name} case: definition tooltip (ModelMappingGoldenTests).");
            Golden.Match($"Packets/Inventory/ItemTooltip-{name}-Short",
                TooltipReplyBody(false, false, definition, 0x0102030405060708ul),
                $"Inventory 0x12 ItemTooltipReply body, {name} case: instance tooltip, not full, no timer (ModelMappingGoldenTests).");
        }

        /// <summary>A definition that reaches the lookup the case is named after; ids from the server's own tables.</summary>
        private static ItemDefinitionManager.ItemDefinition TooltipDefinition(string name)
        {
            byte[] raw = { 0xAA, 0xBB, 0xCC };
            return name switch
            {
                "Plain" => new() { Id = 987654, NameId = 11, DescriptionId = 12, ImageSetId = 13, RawData = raw },
                "Categories" => new() { Id = 987655, NameId = 21, DescriptionId = 22, ImageSetId = 23, RawData = raw,
                    Categories = new List<uint> { 4, 17, 3000 } },
                "Flags" => new() { Id = 987656, NameId = 31, RawData = raw, NoTrade = true, UniqueEquip = true },
                // The Goliath pick: a gathering tool with display stats (area, speed, damage).
                "Tool" => new() { Id = 3255, NameId = 41, RawData = raw, Categories = new List<uint> { 9 } },
                // The first weapon kit of the server's table: affinity and melee / ranged keywords.
                "Weapon" => new() { Id = WeaponCombat.Kits.Keys.Min(), NameId = 51, EquipSlotId = 2, RawData = raw },
                // The first pet of the server's table: the figurine keyword.
                "Figurine" => new() { Id = Pets.Kinds.Select(k => k.Item).Min(), NameId = 61, RawData = raw },
                _ => throw new ArgumentException(name),
            };
        }
    }
}

// LootTables.cs: the definition kinds of the server's loot tables (rewrite step S8; docs/refactor-plan.md, "Static
// data"): what a creature kill, a cavern kill, a treasure chest, an outpost Lost Chest and a Lost Crystal channel give.
// Data: data/definitions/loot/*.json (until step S8 the content files under the world's Resources/Content/loot).
// The world reads them through Game/Content/ContentTables, where a server owner's content override file still wins.
// Every default below is the one the content files' readers had, so a document without a field reads as before.

namespace LandmarkEmulator.Definitions
{
    /// <summary>One rolled loot line: an item definition and an inclusive count range.</summary>
    public sealed class LootRoll
    {
        public uint Item { get; set; }
        public uint Min { get; set; }
        public uint Max { get; set; }
    }

    /// <summary>An extra item rolled with a chance (a chest's extras).</summary>
    public sealed class LootChanceRoll
    {
        public uint Item { get; set; }
        /// <summary>0..1.</summary>
        public double Chance { get; set; }
        public uint Min { get; set; } = 1;
        public uint Max { get; set; } = 1;
    }

    /// <summary>
    /// <c>loot-creature-kills</c>: the loot of one creature kind's kill (ContentTables.KillLoot; the key is the
    /// creature kind's loot key, as Creatures names it). The file's order is kept; the lookup ignores case.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Creature))]
    public sealed class CreatureKillLoot
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "loot-creature-kills";

        /// <summary>The creature kind's loot key ("default_humanoid", "fiery_fungus", "none").</summary>
        public string Creature { get; set; }
        /// <summary>The lines rolled on a kill, in order.</summary>
        public List<LootRoll> Loot { get; set; } = new();
    }

    /// <summary><c>loot-kill-extras</c>: the extra rolls of a world (non-story) kill; one entry, <see cref="Id"/> "kill-extras".</summary>
    [DefinitionKind(Kind, Key = nameof(Id))]
    public sealed class KillExtrasLoot
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "loot-kill-extras";

        /// <summary>The one entry's key.</summary>
        public const string Entry = "kill-extras";

        public string Id { get; set; } = Entry;
        public uint CampfireItem { get; set; } = 3894;
        public double CampfireChance { get; set; } = 0.05;
        public double LumenChance { get; set; } = 0.15;
        public uint LumenMin { get; set; } = 1;
        public uint LumenMax { get; set; } = 3;
        public double RecipeChance { get; set; } = 0.01;
        public double FungusRareChance { get; set; } = 0.03;
    }

    /// <summary><c>loot-cavern-resources</c>: the resource rolled per cavern kill; one entry, <see cref="Id"/> "cavern-resources".</summary>
    [DefinitionKind(Kind, Key = nameof(Id))]
    public sealed class CavernResourcesLoot
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "loot-cavern-resources";

        /// <summary>The one entry's key.</summary>
        public const string Entry = "cavern-resources";

        public string Id { get; set; } = Entry;
        public uint[] Uncommon { get; set; }
        public uint[] Rare { get; set; }
        public double RareChance { get; set; } = 0.08;
        public uint UncommonMin { get; set; } = 1;
        public uint UncommonMax { get; set; } = 3;
    }

    /// <summary>
    /// <c>loot-chests</c>: a chest's loot table, keyed by the table: "cavern-treasure" (surface and cavern treasure
    /// chests, LootChests) and "outpost-lost-chest" (the Lost Chest at a Chaos Cavern outpost, Outposts).
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Id))]
    public sealed class ChestLoot
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "loot-chests";

        /// <summary>The two tables' keys.</summary>
        public const string CavernTreasure = "cavern-treasure", OutpostLostChest = "outpost-lost-chest";

        public string Id { get; set; }
        public uint[] ResourcePool { get; set; }
        public int ResourceRolls { get; set; } = 3;
        public uint ShallowMin { get; set; }
        public uint ShallowMax { get; set; }
        public uint DeepMin { get; set; }
        public uint DeepMax { get; set; }
        public uint ResourceMin { get; set; }
        public uint ResourceMax { get; set; }
        public double RecipeChance { get; set; }
        public double DynamiteChance { get; set; }
        public uint DynamiteItem { get; set; } = 511;
        public List<LootChanceRoll> Extras { get; set; }
    }

    /// <summary><c>loot-lost-crystal</c>: a Lost Crystal channel's completion loot; one entry, <see cref="Id"/> "lost-crystal".</summary>
    [DefinitionKind(Kind, Key = nameof(Id))]
    public sealed class LostCrystalLoot
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "loot-lost-crystal";

        /// <summary>The one entry's key.</summary>
        public const string Entry = "lost-crystal";

        public string Id { get; set; } = Entry;
        public double RecipeChance { get; set; } = 0.6;
        public double SecondRecipeChance { get; set; } = 0.3;
        public double CampfireChance { get; set; } = 0.5;
        public uint CampfireItem { get; set; } = 3894;
        public uint[] AffinityEssences { get; set; }
        public uint AffinityMin { get; set; } = 1;
        public uint AffinityMax { get; set; } = 3;
        public uint AdventureMin { get; set; } = 2;
        public uint AdventureMax { get; set; } = 4;
        public uint LumenMin { get; set; } = 2;
        public uint LumenMax { get; set; } = 5;
    }
}

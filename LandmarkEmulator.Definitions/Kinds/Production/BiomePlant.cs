// BiomePlant.cs: the definition kind of the harvestable plants per biome (rewrite step S6, the hard-coded tables to
// data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/production/biome-plants.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>biome-plants</c>: a harvestable plant (Biome_Generic_Plants_[name]_{Common,Uncommon,Rare}01), the plant items
    /// the sickle gathers from it, and the biomes it grows in (Game/Production/Gathering.cs). A biome's plants are the
    /// entries that list it, in file order; the entries marked <see cref="OtherBiomes"/> grow in every biome no entry
    /// lists.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Name))]
    public sealed class BiomePlant
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "biome-plants";

        /// <summary>The plant's name (the model names' [name]): the key.</summary>
        public string Name { get; set; }
        /// <summary>The common model (Models.txt id).</summary>
        public uint CommonModel { get; set; }
        /// <summary>The uncommon model.</summary>
        public uint UncommonModel { get; set; }
        /// <summary>The rare model.</summary>
        public uint RareModel { get; set; }
        /// <summary>The plain plant item (from a common plant).</summary>
        public uint Item { get; set; }
        /// <summary>The (Large) plant item, from an uncommon plant (the plain item where there is none).</summary>
        public uint LargeItem { get; set; }
        /// <summary>The (Perfect) plant item, from a rare plant (the plain item where there is none).</summary>
        public uint PerfectItem { get; set; }
        /// <summary>The biomes (VoxelBiomes ids) it grows in, in the order the server first meets them.</summary>
        public List<int> Biomes { get; set; } = new();
        /// <summary>It also grows in every biome no entry lists.</summary>
        public bool OtherBiomes { get; set; }
    }
}

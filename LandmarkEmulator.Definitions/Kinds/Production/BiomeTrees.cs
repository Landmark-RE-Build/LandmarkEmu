// BiomeTrees.cs: the definition kind of the trees the server grows per biome (rewrite step S6, the hard-coded tables
// to data files; docs/refactor-plan.md, "Static data").
// Data: data/definitions/production/biome-trees.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>biome-trees</c>: the trees of one biome on the old tree lists (Game/Production/Gathering.cs; a biome with
    /// placement sets gets its trees from the sets instead): the tree models, how many spots get a tree, and the wood a
    /// felled one gives. The entry marked <see cref="OtherBiomes"/> (exactly one) is for every biome no entry lists.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Name))]
    public sealed class BiomeTrees
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "biome-trees";

        /// <summary>The biome's name (VoxelBiomes), or a name for the every-other-biome entry: the key.</summary>
        public string Name { get; set; }
        /// <summary>The biomes (VoxelBiomes ids) these trees grow in; none for the every-other-biome entry.</summary>
        public List<int> Biomes { get; set; } = new();
        /// <summary>The trees of every biome no entry lists (exactly one entry).</summary>
        public bool OtherBiomes { get; set; }
        /// <summary>The tree models (Models.txt ids); a spot picks one by its roll.</summary>
        public List<uint> Models { get; set; } = new();
        /// <summary>The chance per candidate spot that a tree grows there.</summary>
        public float Density { get; set; }
        /// <summary>The wood item a felled tree gives.</summary>
        public uint Wood { get; set; }
        /// <summary>Where the values come from (a reader's note; the server does not read it).</summary>
        public string Note { get; set; }
    }
}

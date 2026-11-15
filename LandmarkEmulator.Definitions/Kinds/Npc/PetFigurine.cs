// PetFigurine.cs: the definition kind of the pets a figurine summons (rewrite step S6, the hard-coded tables to data files;
// docs/refactor-plan.md, "Static data"). Data: data/definitions/npc/pets.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>pets</c>: one pet, the figurine item that summons it, its texts and its look (Game/Npc/Pets.cs). Names and
    /// descriptions are client text ids, the icon an ImageSets id, the model a Models.txt row.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(Item))]
    public sealed class PetFigurine
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "pets";

        /// <summary>The figurine that summons the pet (a server item id).</summary>
        public uint Item { get; set; }
        /// <summary>The pet's name in the server's logs.</summary>
        public string Name { get; set; }
        /// <summary>The figurine's name (text id).</summary>
        public uint FigurineName { get; set; }
        /// <summary>The figurine's description (text id).</summary>
        public uint FigurineDescription { get; set; }
        /// <summary>The pet's name over its head (text id).</summary>
        public uint PetName { get; set; }
        /// <summary>The figurine's icon (ImageSets id).</summary>
        public uint Icon { get; set; }
        /// <summary>The pet's model (Models.txt row).</summary>
        public uint Model { get; set; }
    }
}

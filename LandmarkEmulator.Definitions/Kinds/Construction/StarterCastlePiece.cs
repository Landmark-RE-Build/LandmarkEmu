// StarterCastlePiece.cs: the definition kind of the Starter Castle designs (rewrite step S6, the hard-coded tables to
// data files; docs/refactor-plan.md, "Static data"). Data: data/definitions/construction/starter-castle-pieces.json.

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>starter-castle-pieces</c>: one Starter Castle design (the client's ExportedTemplateCategoryMap category 1
    /// "Starter Castle"), served from the client's own .otd file, not stored per character
    /// (Game/Construction/Templates.cs). <b>The order is fixed</b>: a piece's design guid is "ST" + its index in the file,
    /// and the client caches designs by guid.
    /// </summary>
    [DefinitionKind(Kind, Key = nameof(TemplateId))]
    public sealed class StarterCastlePiece
    {
        /// <summary>The kind id.</summary>
        public const string Kind = "starter-castle-pieces";

        /// <summary>The piece's name (a client text id).</summary>
        public uint NameId { get; set; }
        /// <summary>The .otd file in the client's template folder, without the extension.</summary>
        public string File { get; set; }
        /// <summary>
        /// The live template database id: the ExportedTemplateCategoryMap TEMPLATE_ID the Designs window compares with
        /// TemplateBasicData +0xec, and the grantId of the piece's design item.
        /// </summary>
        public uint TemplateId { get; set; }
        /// <summary>The design item that unlocks the piece (0: none).</summary>
        public uint ItemId { get; set; }
        /// <summary>Every character has it.</summary>
        public bool Default { get; set; }
    }
}

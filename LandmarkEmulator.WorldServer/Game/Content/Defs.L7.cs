// Defs.L7.cs: part of the static partial class Defs (main file: Defs.cs). The definition kinds the Construction lane
// (L7) moves from hard-coded tables to data/definitions in step S6 (the starter castle template, ...), one Defs.X
// member per kind, read from the definition store as the main file's are (docs/refactor-plan.md, "Static data"). Owned
// by L7 (pre-Phase-4 fixups).

namespace LandmarkEmulator.WorldServer.Game.Content
{
    public static partial class Defs
    {
        /// <summary>The Starter Castle designs, in their fixed order (a piece's guid is "ST" + its index; Templates.cs).</summary>
        public static DefinitionSet<StarterCastlePiece> StarterCastlePieces => DefinitionStore.Current<StarterCastlePiece>();
    }
}

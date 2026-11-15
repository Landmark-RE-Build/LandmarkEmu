// Defs.L11.cs: part of the static partial class Defs (main file: Defs.cs). The definition kinds the World lane (L11)
// moves from hard-coded tables to data/definitions in step S6 (the landmarks of Landmark, outpost credits, ...), one
// Defs.X member per kind, read from the definition store as the main file's are (docs/refactor-plan.md, "Static data").
// Owned by L11 (pre-Phase-4 fixups).

namespace LandmarkEmulator.WorldServer.Game.Content
{
    public static partial class Defs
    {
        /// <summary>The Landmarks of Landmark winners and their landscapes (Game/World/LandmarksOfLandmark.Table.cs).</summary>
        public static DefinitionSet<LandmarkOfLandmark> LandmarksOfLandmark => DefinitionStore.Current<LandmarkOfLandmark>();

        /// <summary>The outpost ruins' credits (Game/World/OutpostSites.cs).</summary>
        public static DefinitionSet<OutpostRuinCredit> OutpostRuinCredits => DefinitionStore.Current<OutpostRuinCredit>();
    }
}

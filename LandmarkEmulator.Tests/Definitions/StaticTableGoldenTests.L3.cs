// StaticTableGoldenTests.L3.cs: lane L3's (Fixtures) part of the S0 table list (Phase 4 core-unblock; docs/refactor-plan.md,
// "Static data"): the hard-coded tables of Game/Fixtures that step S6 moves to data/definitions, recorded before the move.

namespace LandmarkEmulator.Tests.Definitions
{
    public sealed partial class StaticTableGoldenTests
    {
        /// <summary>L3's tables: the moving platforms' placement packs, moving parts and docks (Props.Platforms.cs).</summary>
        private static readonly Row[] L3Rows =
        {
            R(typeof(Props), "platformPacks", () => Props.PlatformPacksForTests),
            R(typeof(Props), "platformParts", () => Props.PlatformPartsForTests),
            R(typeof(Props), "platformDocks", () => Props.PlatformDocksForTests),
        };
    }
}

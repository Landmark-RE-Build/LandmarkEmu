// Test seams (docs/refactor-plan.md, "Phase 1 safety nets"): internal accessors over private state of Gathering
// that the Phase 1 goldens read or replace. The test assembly sees internal members (InternalsVisibleTo in the
// project file).
//
// Why they exist: the golden harnesses used to reach this state by reflection, with the member name as a string. The
// server rework moves and renames such members, and a string lookup then fails only when the test runs. With these
// accessors the tests name the member at compile time: a step that moves the field re-points the accessor (one line
// here), or the tests stop compiling; never a silent run-time break.
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its member, or calls it); game code
// never calls them. Adding them changed no existing method (checked with tools/refactor/IlCompare).
// Two private nested types block a typed accessor: the generated nodes (Node) are exposed as a projection of the
// fields the tests read (NodesForTests), the queued respawns (a list of a private Pool) as their count, and the census
// (a private Census) is run and queued in one call, as the census thread does (RunCensusForTests).
namespace LandmarkEmulator.WorldServer.Game.Production
{
    public static partial class Gathering
    {
        /// <summary>The lock around the regions, the rolled populations and the census bookkeeping (<c>sync</c>).</summary>
        internal static object SyncForTests => sync;

        /// <summary>The generator each landscape's population was rolled with (<c>rolled</c>; under <see cref="SyncForTests"/>).</summary>
        internal static Dictionary<uint, string> RolledForTests => rolled;

        /// <summary>Landscapes whose census was requested (<c>censusRequested</c>; under <see cref="SyncForTests"/>).</summary>
        internal static HashSet<uint> CensusRequestedForTests => censusRequested;

        /// <summary>The current generator's name (<c>Generator</c>).</summary>
        internal static string GeneratorForTests => Generator;

        /// <summary>Runs a landscape's census here and queues its result for the world tick (<c>censusDone.Enqueue(RunCensus(...))</c>, the census thread's step).</summary>
        internal static void RunCensusForTests(uint zone, string generator) => censusDone.Enqueue(RunCensus(zone, generator));

        /// <summary>The respawn model (<c>Respawn</c>, whose setter is private: the setting ProceduralRespawn).</summary>
        internal static RespawnModel RespawnForTests { get => Respawn; set => Respawn = value; }

        /// <summary>The generated nodes of every region as (guid, landscape, type name, standing, spawn) (<c>regions</c>, a projection: see the header; enumerate under <see cref="SyncForTests"/>).</summary>
        internal static IEnumerable<(ulong Guid, uint Zone, string Type, bool Standing, PlayerUpdateAddLightweightProp Spawn)> NodesForTests => regions.Values.SelectMany(nodes => nodes).Select(n => (n.Guid, n.Zone, n.Type.ToString(), n.Standing, n.Spawn));

        /// <summary>How many respawns the min / max model has queued (<c>respawns.Count</c>; under <see cref="SyncForTests"/>).</summary>
        internal static int QueuedRespawnsForTests => respawns.Count;

        /// <summary>The Charmed tools (<c>CharmedTools</c>).</summary>
        internal static HashSet<uint> CharmedToolsForTests => CharmedTools;

        /// <summary>The speed-burst tools (<c>SpeedBurstTools</c>).</summary>
        internal static HashSet<uint> SpeedBurstToolsForTests => SpeedBurstTools;

        /// <summary>Biome to its trees (<c>treeKinds</c>; a private nested type, so typed object).</summary>
        internal static object TreeKindsForTests => treeKinds;

        /// <summary>The tree models of every other biome (<c>fallbackTrees.Models</c>; its density and wood are scalars, which a table golden cannot hold).</summary>
        internal static uint[] FallbackTreeModelsForTests => fallbackTrees.Models;

        /// <summary>Biome to its harvestable plants (<c>plantKinds</c>; a private nested type, so typed object).</summary>
        internal static object PlantKindsForTests => plantKinds;

        /// <summary>The plants of every other biome (<c>fallbackPlants</c>; typed object).</summary>
        internal static object FallbackPlantsForTests => fallbackPlants;
    }
}

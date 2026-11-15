// Test seams (docs/refactor-plan.md, Part 1 step P0a): internal accessors over private state of Achievements
// that the tests read or replace. The test assembly sees internal members (InternalsVisibleTo in
// LandmarkEmulator.WorldServer.csproj).
//
// Why they exist: the tests used to reach this state by reflection, with the member name as a string. The server
// rework moves and renames such members, and a string lookup then fails only when the test runs. With these accessors
// the tests name the member at compile time: a step that moves the field re-points the accessor (one line here), or
// the tests stop compiling; never a silent run-time break.
//
// Rules: internal, expression-bodied, no logic (each one only reads or assigns its field); game code never calls them.
// Adding them changed no existing method (checked with tools/refactor/IlCompare).
namespace LandmarkEmulator.WorldServer.Game.Progression
{
    public static partial class Achievements
    {
        /// <summary>The achievement definitions by id (<c>achievements</c>; filled by Load).</summary>
        internal static Dictionary<uint, Achievement> AchievementsForTests => achievements;

        /// <summary>The objective-text index (<c>objectivesByText</c>; built on first use, null to rebuild).</summary>
        internal static Dictionary<string, List<uint>> ObjectivesByTextForTests { get => objectivesByText; set => objectivesByText = value; }

        /// <summary>The objective text lookup (<c>objectiveText</c>): tests give the NPC quest text search texts of their own.</summary>
        internal static Func<uint, string> ObjectiveTextForTests { get => objectiveText; set => objectiveText = value; }

        /// <summary>The goal tiers (<c>Tiers</c>, Defs.GoalTiers as a private record: typed object, the tests only dump it).</summary>
        internal static object TiersForTests => Tiers;

        /// <summary>The advanced tutorial goals (<c>TutorialGoals</c>, Defs.TutorialGoals as a private record: typed object, the tests only dump it).</summary>
        internal static object TutorialGoalsForTests => TutorialGoals;

        /// <summary>The NPC quest goals (<c>NpcQuests</c>, Defs.NpcQuestGoals as a private record: typed object, the tests only dump it).</summary>
        internal static object NpcQuestsForTests => NpcQuests;
    }
}

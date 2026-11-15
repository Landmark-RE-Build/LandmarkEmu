// AchievementKinds.cs: the definition kind of the goal definitions sent to the client (rewrite step S3;
// docs/refactor-plan.md, "Static data"). The wire record lives in Protocol (Zone/Records/Definitions/Achievements/).

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// <c>achievements</c>: every goal of the AchievementBase sub 3 (AchievementInitialize) list, one
    /// <see cref="AchievementRecord"/> per entry, keyed by its id, in wire order (the captured list first, then the goals
    /// the server makes itself). The order matters beyond the wire: the server patches each character's progress into
    /// the sent list at offsets that follow it.
    /// </summary>
    [DefinitionKind(Id, Entry = typeof(AchievementRecord), Key = nameof(AchievementRecord.Id))]
    public static class AchievementsKind
    {
        /// <summary>The kind id.</summary>
        public const string Id = "achievements";

        /// <summary>The file of the captured list (from the 71-AchievementBase dump).</summary>
        public const string CapturedFile = "achievements/captured.json";
    }
}

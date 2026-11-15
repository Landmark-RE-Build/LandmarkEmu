// AchievementBase 0x92: the sub-opcodes, written by hand next to the messages (the client's packet-id tables do not
// list the family, so tools/refactor/zone_subs.py generates none; docs/packets/recipe.md "Before you start").
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>The sub-opcodes of AchievementBase 0x92 (u8) the server uses (client dispatcher 0.589 FUN_142d92750).</summary>
    public static class AchievementSub
    {
        /// <summary>S→C <see cref="AchievementAdd"/>.</summary>
        public const uint Add = 2;
        /// <summary>S→C <see cref="AchievementInitialize"/>.</summary>
        public const uint Initialize = 3;
        /// <summary>S→C <see cref="AchievementComplete"/>.</summary>
        public const uint Complete = 4;
        /// <summary>S→C <see cref="AchievementObjectiveActivated"/>.</summary>
        public const uint ObjectiveActivated = 6;
        /// <summary>S→C <see cref="AchievementObjectiveUpdate"/>.</summary>
        public const uint ObjectiveUpdate = 7;
        /// <summary>S→C <see cref="AchievementObjectiveComplete"/>.</summary>
        public const uint ObjectiveComplete = 8;
        /// <summary>S→C <see cref="AchievementTrackerInitialize"/>.</summary>
        public const uint TrackerInitialize = 0x0B;
        /// <summary>C→S <see cref="AchievementTrackerUpdate"/>.</summary>
        public const uint TrackerUpdate = 0x0C;
        /// <summary>S→C <see cref="AchievementGlobalAnnounce"/>.</summary>
        public const uint GlobalAnnounce = 0x0F;
    }
}

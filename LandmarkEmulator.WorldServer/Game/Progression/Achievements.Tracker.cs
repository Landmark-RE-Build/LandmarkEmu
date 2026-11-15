// Achievements.Tracker.cs: part of the partial class Achievements (main file: Achievements.cs).
//
// The Goals tracker (watch list): TrackerInitialize, the recipe goals the crafting window may watch, dropping completed
// goals from the tracked set, and the client's TrackerUpdate (the one AchievementBase request the server handles; its
// model is AchievementTrackerUpdate, its handler Network/Handlers/Progression/AchievementHandler).

namespace LandmarkEmulator.WorldServer.Game.Progression
{
    public static partial class Achievements
    {
        /// <summary>
        /// <see cref="AchievementTrackerInitialize"/> (sub 0x0B {u32 n, n × u32 achievement}): the goals the Goals panel
        /// (watch list) shows — the ones the player chose to track, or else the first unfinished Getting Started goal.
        /// </summary>
        private static void SendTracker(Player session)
        {
            uint[] tracked = Unlocks.Values(session.PlayerGuid, Unlocks.TrackedAchievement).ToArray();
            if (tracked.Length == 0)
                lock (sync)
                    tracked = GettingStarted.Where(id => achievements.ContainsKey(id) && !IsComplete(session.PlayerGuid, achievements[id]))
                        .Take(1).ToArray();
            session.Send(new AchievementTrackerInitialize { Achievements = tracked.ToList() });
        }

        /// <summary>Most goals one player may track.</summary>
        private const int MaxTracked = 64;

        /// <summary>
        /// The goal a recipe record's TrackerAchievementId (record +0x40) may name: the recipe's
        /// TRACKER_ACHIEVEMENT_ID when that goal is one the client gets (the Journal's Replicator goals), else 0.
        /// <para>
        /// Why (trace 2026-10-18, "the Watch button in the craft menus does not work"): the crafting window's Watch
        /// button (0.695 CraftingWidget CraftingView.as) is enabled only when the selected recipe's AchievementId column
        /// is not "0" and, when clicked, calls ObjectivesController.SetTrackingAchievement(AchievementId, selected)
        /// (native FUN_143605450 → FUN_142e33840). That adds the id to the player's tracked set (player +0x1e600, the
        /// set the window's IsTracking column reads, row builder FUN_14360e950), tells the watch list (FUN_14355baa0)
        /// and sends TrackerUpdate. The watch list shows the goal only if the client holds its record
        /// (FUN_14355baa0 → FUN_142e2f980 lookup → FUN_14355d070 row with the record's ObjectiveItemHint: item, count,
        /// image, recipe → the recipe's components); without a record nothing appears, so the button looks dead [P].
        /// 186 of the 363 station recipes with a tracker id have their goal in the live capture (one objective "the item
        /// name", one ObjectiveItemHint, "can watch after completion" set, e.g. 1558 Cut Agate → 728). The other 177
        /// (e.g. 38 Smelted Copper → 306, 17 → 146) have no record anywhere: the 20 Apr 2015 notes (P3248-P3253) say
        /// the Journal's recipe tab holds a recipe goal for every recipe that is not free (free recipes need no
        /// tracking). Sending 0 for those disables the button instead of leaving a button that does nothing
        /// [I: what live put in +0x40 for those recipes is not captured].
        /// </para>
        /// </summary>
        public static uint WatchableGoal(uint trackerAchievementId)
            => trackerAchievementId != 0 && achievements.ContainsKey(trackerAchievementId) ? trackerAchievementId : 0;

        /// <summary>
        /// A completed goal leaves the tracked set: the client's AchievementComplete handler (FUN_142e2e390) drops the id
        /// from its set (player +0x1e600) whether or not the goal may be watched again [P], so the server drops it too —
        /// otherwise the next TrackerInitialize (relog, the next Getting Started goal) would put it back. Watching it again
        /// (a Replicator goal has "can watch after completion") arrives as a new TrackerUpdate.
        /// </summary>
        private static void StopTrackingCompleted(Player session, uint achievementId)
        {
            List<uint> tracked = Unlocks.Values(session.PlayerGuid, Unlocks.TrackedAchievement);
            if (tracked.Remove(achievementId))
                Unlocks.Replace(session, Unlocks.TrackedAchievement, tracked);
        }

        /// <summary>
        /// The client's TrackerUpdate (<see cref="AchievementTrackerUpdate"/>): goals now tracked or no longer tracked. Kept
        /// per character and sent back at login (TrackerInitialize). Ids of goals the server doesn't have are not kept:
        /// the client can show nothing for them. A change of more than <see cref="MaxTracked"/> goals, or one that would
        /// track more than that, is ignored.
        /// </summary>
        public static void TrackerUpdate(Player player, IReadOnlyList<uint> changed, bool removed)
        {
            Player session = player;
            if (changed.Count > MaxTracked)
                return;
            var tracked = Unlocks.Values(session.PlayerGuid, Unlocks.TrackedAchievement).ToHashSet();
            if (removed)
                tracked.ExceptWith(changed);
            else
                tracked.UnionWith(changed.Where(achievements.ContainsKey));
            if (tracked.Count > MaxTracked)
                return;
            Unlocks.Replace(session, Unlocks.TrackedAchievement, tracked);
            log.Debug($"{session.CharacterName} {(removed ? "stops tracking" : "tracks")} {string.Join(", ", changed)}; tracked now {string.Join(", ", tracked)}.");
            // Your Home Is Your Castle: "Open your Journal [J] and right-click on "Props To You" in the Getting Started
            // category to track it" (1322) — the right-click arrives as this TrackerUpdate with 480 in the list.
            if (!removed && changed.Contains(PropsToYou))
                Progress(session, TrackPropsToYou);
        }
    }
}

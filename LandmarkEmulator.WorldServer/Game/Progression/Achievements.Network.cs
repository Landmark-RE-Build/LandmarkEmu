// Achievements.Network.cs: part of the partial class Achievements (main file: Achievements.cs).
//
// AchievementBase packets to the client: the per-character Initialize list at zone-in, one record with a character's progress,
// AchievementAdd, the GlobalAnnounce of capstone titles to everyone and ObjectiveActivated, all as models
// (Protocol/Zone/Messages/Achievement/).

namespace LandmarkEmulator.WorldServer.Game.Progression
{
    public static partial class Achievements
    {
        /// <summary>
        /// Zone-in: the captured list with this character's progress patched in (objective state and count, start and
        /// completion times, progress), then the tracker with the active Getting Started goal.
        /// </summary>
        public static void SendInitial(Player session)
        {
            if (template == null)
                return;
            ulong character = session.PlayerGuid;
            HashSet<uint> dailies = DailyGoals.Assign(session);
            var catchUp = new List<CharacterObjectiveModel>();
            ZonePacket packet;
            lock (sync)
            {
                CatchUpSteps(character, catchUp);   // tutorial step goals (Achievements.Tutorial.cs)
                // Every record but the Daily goals this character doesn't have today and the goal tiers it hasn't
                // unlocked yet (those come one by one as AchievementAdd, Achievements.Tiers.cs).
                var kept = achievements.Values.Where(a => (!a.Daily || dailies.Contains(a.Id)) && IsAvailable(character, a))
                    .OrderBy(a => a.RecordStart).ToList();
                ulong now = (ulong)GameClock.UtcNowOffset.ToUnixTimeSeconds();
                // Written under the lock: the records are the shared definition records with this character's fields set.
                packet = ZonePacket.Of(new AchievementInitialize { Achievements = kept.Select(a => RecordFor(character, a, now)).ToList() });
            }
            Save(catchUp);
            session.Send(packet);
            SendTracker(session);
        }

        /// <summary>
        /// One achievement record (FUN_142b7ca00; the layout is in docs/protocol.md "Achievements") with this character's
        /// progress set: each objective's state and count, the start and completion times, the progress float and the
        /// reward bundles' recipient guid. The definition record (<see cref="records"/>, decoded from the template with
        /// the <see cref="AchievementRecord"/> codec) is updated in place and written with the codec; every per-character
        /// field is set on each call, so nothing of the previous character is left. The same record is an Initialize
        /// list element (<see cref="AchievementInitialize"/>, sub 3) and the whole body of <see cref="AchievementAdd"/>
        /// (sub 2: 0.589 reader FUN_142d8c370 / 0.695 FUN_142e2a340 read it with the same record reader as the list).
        /// Call under <see cref="sync"/>, and write the packet before leaving it.
        /// </summary>
        private static AchievementRecord RecordFor(ulong character, Achievement a, ulong now)
        {
            GoalRecord goal = records[a.Id];
            AchievementRecord rec = goal.Record;
            bool started = false;
            for (int i = 0; i < a.Objectives.Count; i++)
            {
                var (state, current) = StateOf(character, a.Objectives[i], a);
                rec.Objectives[i].Status = state;
                rec.Objectives[i].Count = current;
                started |= state != 0;
            }
            bool complete = IsComplete(character, a);
            // Start/completion times are only shown; the server doesn't keep them, so use "now" when set.
            rec.TimeStarted = started ? now : 0;
            rec.TimeFinished = complete ? now : 0;
            rec.Progress = complete ? 1f : ProgressOf(character, a);
            // The capture's reward bundles name the captured character as the recipient; name this one instead.
            foreach (AchievementRewardBundle bundle in goal.Recipients)
                bundle.RecipientId = character;
            return rec;
        }

        /// <summary>
        /// <see cref="AchievementAdd"/> (AchievementBase sub 2 {one achievement record}): the client adds the goal to
        /// its list (handler 0.589 FUN_142d8f4a0 / 0.695 FUN_142e2d470: a new achievement object filled from the
        /// record, filed by id with its name and objective texts) so it shows in the Journal without a new Initialize.
        /// </summary>
        public static void SendAdd(Player session, Achievement a)
        {
            ZonePacket packet;
            lock (sync)
                packet = ZonePacket.Of(new AchievementAdd { Record = RecordFor(session.PlayerGuid, a, (ulong)GameClock.UtcNowOffset.ToUnixTimeSeconds()) });
            session.Send(packet);
            log.Info($"{session.CharacterName}: goal {a.Id} added (AchievementAdd).");
        }

        /// <summary>
        /// The GlobalAnnounce (<see cref="AchievementGlobalAnnounce"/>) of a capstone title to everyone online: the
        /// player's name as the name block's first part.
        /// </summary>
        private static void Announce(Player player, Achievement a, uint textId)
        {
            PlayerManager.Snapshot().SendToAll(new AchievementGlobalAnnounce
            {
                AchievementId = a.Id, TextId = textId, Name = new NameBlock { First = player.CharacterName ?? "" }, PlayerGuid = player.PlayerGuid,
            });
            log.Info($"Announced {player.CharacterName}'s achievement {a.Id} (text {textId}) to everyone.");
        }

        /// <summary>ObjectiveActivated for an objective that has just become active: current 0, its count (at least 1).</summary>
        private static AchievementObjectiveActivated Activated(Achievement a, Objective o)
            => new() { AchievementId = a.Id, ObjectiveId = o.Id, Current = 0, Required = Math.Max(o.Required, 1) };
    }
}

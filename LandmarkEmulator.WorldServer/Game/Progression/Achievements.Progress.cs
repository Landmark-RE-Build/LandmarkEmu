// Achievements.Progress.cs: part of the partial class Achievements (main file: Achievements.cs).
//
// A character's goal progress: objective states (saved or default), completion and the completion fraction, loading at
// login, counting towards an objective (by id or by its text), completing a goal (rewards, meta goals, unlocked tiers,
// the next Getting Started goal), resets, the Luminary Score and saving objective rows.

namespace LandmarkEmulator.WorldServer.Game.Progression
{
    public static partial class Achievements
    {
        /// <summary>A character's objective state: saved progress, or the default for a character who hasn't touched it.</summary>
        private static (byte State, uint Current) StateOf(ulong character, Objective objective, Achievement owner)
        {
            if (progress.TryGetValue(character, out var mine) && mine.TryGetValue(objective.Id, out var saved))
                return saved;
            int chain = Array.IndexOf(GettingStarted, owner.Id);
            if (chain >= 0)
                return (chain == 0 ? (byte)1 : (byte)0, 0);
            // Elsewhere objectives the captured player had finished start active; the rest keep the captured state
            // (0 for ones that unlock later, such as dailies and "complete these first" goals).
            return (objective.CapturedState == 2 ? (byte)1 : objective.CapturedState, 0);
        }

        private static bool IsComplete(ulong character, Achievement a) =>
            a.Objectives.Count > 0 && a.Objectives.All(o => StateOf(character, o, a).State == 2);

        /// <summary>Completion fraction shown by the client: counts done over counts required, all objectives.</summary>
        private static float ProgressOf(ulong character, Achievement a)
        {
            long required = a.Objectives.Sum(o => (long)Math.Max(o.Required, 1));
            long done = a.Objectives.Sum(o => (long)Math.Min(StateOf(character, o, a).Current, Math.Max(o.Required, 1)));
            return required == 0 ? 0f : (float)done / required;
        }

        /// <summary>Loads a character's saved progress (at login).</summary>
        public static void LoadCharacter(ulong character)
        {
            var rows = Db.Characters.GetObjectives(character);
            lock (sync)
                progress[character] = rows.ToDictionary(r => r.ObjectiveId, r => (r.State, r.Current));
        }

        /// <summary>
        /// Counts something the player did towards an objective. Only active objectives count. Sends ObjectiveUpdate,
        /// then ObjectiveComplete when the required count is reached, then completes the achievement (rewards, next
        /// Getting Started goal) when it was the last objective. Saves the change.
        /// </summary>
        public static void Progress(Player session, uint objectiveId, uint amount = 1)
        {
            // Lost Crystal reached (TASKS 5.10): the one server event for it is the daily Cavern Crawler count
            // (Outposts → DailyGoals.CrystalReached → objective 665 + 588), which arrives here whether or not that daily
            // is assigned today; it also counts for Speak Friend and Enter 622 and its tiers 623 / 624.
            if (objectiveId == DailyGoals.CavernCrawler + 588 && amount > 0)
                ProgressByText(session, "Lost Crystal reached", amount);
            if (!byObjective.TryGetValue(objectiveId, out Achievement a))
                return;
            Objective o = a.Objectives.First(x => x.Id == objectiveId);
            ulong character = session.PlayerGuid;
            var saves = new List<CharacterObjectiveModel>();
            bool achievementDone = false;
            lock (sync)
            {
                // A goal tier not unlocked yet (the client doesn't have it): nothing counts for it.
                if (!IsAvailable(character, a))
                    return;
                var (state, current) = StateOf(character, o, a);
                // Not started yet (captured state 0: meta goals "<X> completed", the secret emote goals, Guild joined,
                // Blocks removed ...): the first thing that counts for it starts it (ObjectiveActivated), so every goal
                // can be earned. Dailies and the Getting Started chain are started by their own rules.
                if (state == 0 && !a.Daily && Array.IndexOf(GettingStarted, a.Id) < 0)
                {
                    state = 1;
                    Set(character, a, o, 1, 0, saves);
                    session.Send(Activated(a, o));
                }
                if (state != 1)
                    return;
                uint required = Math.Max(o.Required, 1);
                current = (uint)Math.Min((long)current + amount, required);
                state = current >= required ? (byte)2 : (byte)1;
                Set(character, a, o, state, current, saves);
                float fraction = ProgressOf(character, a);
                if (state == 1)
                    session.Send(new AchievementObjectiveUpdate { AchievementId = a.Id, ObjectiveId = o.Id, Current = current, Progress = fraction });
                else
                {
                    session.Send(new AchievementObjectiveComplete { AchievementId = a.Id, ObjectiveId = o.Id, Progress = fraction });
                    achievementDone = IsComplete(character, a);
                    // Tutorial step goals: the next step starts once this one is done (Achievements.Tutorial.cs).
                    if (!achievementDone && IsStepGoal(a.Id))
                        ActivateNextStep(character, a, saves, session);
                }
            }
            if (achievementDone)
                Complete(session, a, saves);
            Save(saves);
        }

        private static Dictionary<string, List<uint>> objectivesByText;

        /// <summary>Objective ids by their text (lower case), e.g. "sand harvested", "regal fireplace recipe unlocked".</summary>
        private static Dictionary<string, List<uint>> ObjectivesByText
        {
            get
            {
                if (objectivesByText != null)
                    return objectivesByText;
                var map = new Dictionary<string, List<uint>>();
                foreach (Achievement a in achievements.Values)
                    foreach (Objective o in a.Objectives)
                    {
                        string text = LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(o.TextId)?.Trim().ToLowerInvariant();
                        if (string.IsNullOrEmpty(text))
                            continue;
                        if (!map.TryGetValue(text, out var list))
                            map[text] = list = new List<uint>();
                        list.Add(o.Id);
                    }
                return objectivesByText = map;
            }
        }

        /// <summary>
        /// Counts towards every objective whose text is exactly <paramref name="text"/> (case-insensitive);
        /// <paramref name="unmappedOnly"/> leaves out the objectives a meta goal's capture map names (those count by the
        /// map, <see cref="Complete"/>); <paramref name="except"/>: an objective the caller already counted by its id.
        /// </summary>
        private static void ProgressByText(Player session, string text, uint amount = 1, bool unmappedOnly = false, uint except = 0)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;
            if (!ObjectivesByText.TryGetValue(text.Trim().ToLowerInvariant(), out List<uint> ids))
                return;
            // Dailies are counted by DailyGoals. The goal tiers open now are picked before counting, so the count that
            // completes one tier (and unlocks the next, e.g. the 10th "Monsters killed") does not count for the next
            // tier too (inferred: the live rule is not known).
            List<uint> open;
            lock (sync)
                open = ids.Where(id => id != except && !byObjective[id].Daily && IsAvailable(session.PlayerGuid, byObjective[id])
                    && !(unmappedOnly && mappedObjectives.Contains(id))).ToList();
            foreach (uint id in open)
                Progress(session, id, amount);
        }

        /// <summary>
        /// Like <see cref="ProgressByText"/> for several texts at once (e.g. every name of one prop): each objective any
        /// of them names counts once, so one placement never counts twice for one objective.
        /// </summary>
        private static void ProgressByTexts(Player session, IEnumerable<string> texts, uint amount = 1)
        {
            var ids = new HashSet<uint>();
            foreach (string text in texts)
                if (!string.IsNullOrWhiteSpace(text) && ObjectivesByText.TryGetValue(text.Trim().ToLowerInvariant(), out List<uint> found))
                    ids.UnionWith(found);
            if (ids.Count == 0)
                return;
            List<uint> open;
            lock (sync)
                open = ids.Where(id => !byObjective[id].Daily && IsAvailable(session.PlayerGuid, byObjective[id])).ToList();
            foreach (uint id in open)
                Progress(session, id, amount);
        }

        /// <summary>An achievement is done: tell the client, give the reward items, start the next Getting Started goal.</summary>
        private static void Complete(Player session, Achievement a, List<CharacterObjectiveModel> saves)
        {
            session.Send(new AchievementComplete { AchievementId = a.Id });
            StopTrackingCompleted(session, a.Id);
            // Meta goals: "<achievement name> completed" — only for objectives no capture map names. The maps below are
            // the live link; by text alone, 656 A Light in the Darkness (500 Lightstones) would also tick There Can Be
            // Only One's 1091 "A Light in the Darkness completed", which the map gives to 606 Beacon of Hope (the 10
            // Radiance kills), and finishing a Water tier would tick both 1086 and 1087 (goals audit 2026-10-16).
            ProgressByText(session, (LandmarkEmulator.Shared.GameTable.Text.TextManager.Instance.GetTextForId(a.NameId) ?? "") + " completed", 1, unmappedOnly: true);
            foreach ((uint item, uint count) in a.Rewards)
                session.GiveItem(item, Math.Max(count, 1));
            log.Info($"{session.CharacterName} completed achievement {a.Id}.");
            foreach ((uint item, _) in a.Rewards)
                if (AnnouncedTitles.TryGetValue(item, out uint announce))
                    Announce(session, a, announce);
            // Meta goals by the capture's own objective → child map (TASKS 5.9): also covers the children whose
            // objective text differs from their name ("If It Bleeds ... Completed", "Between a Rock ... Completed").
            if (metaObjectivesByChild.TryGetValue(a.Id, out List<uint> metaObjectives))
                foreach (uint objective in metaObjectives)
                    Progress(session, objective);
            // The next goal tier ("Unlocks ..." on the wiki pages) arrives as AchievementAdd.
            if (unlockedByTier.TryGetValue(a.Id, out List<Achievement> unlocked))
                foreach (Achievement tier in unlocked)
                    SendAdd(session, tier);

            int chain = Array.IndexOf(GettingStarted, a.Id);
            if (chain < 0 || chain + 1 >= GettingStarted.Length || Get(GettingStarted[chain + 1]) is not Achievement next)
                return;
            lock (sync)
                foreach (Objective o in next.Objectives)
                {
                    // A tutorial step goal starts with its first step only (Achievements.Tutorial.cs).
                    if (IsStepGoal(next.Id))
                    {
                        ActivateNextStep(session.PlayerGuid, next, saves, session);
                        break;
                    }
                    if (StateOf(session.PlayerGuid, o, next).State != 0)
                        continue;
                    Set(session.PlayerGuid, next, o, 1, 0, saves);
                    session.Send(Activated(next, o));
                }
            SendTracker(session);
        }

        /// <summary>Puts an achievement's objectives in a state (Daily goals: active and at 0 when given, 0 when dropped).</summary>
        public static void ResetObjectives(ulong character, uint achievementId, byte state)
        {
            if (!achievements.TryGetValue(achievementId, out Achievement a))
                return;
            var saves = new List<CharacterObjectiveModel>();
            lock (sync)
                foreach (Objective o in a.Objectives)
                    Set(character, a, o, state, 0, saves);
            Save(saves);
        }

        /// <summary>Is the achievement complete for this character?</summary>
        /// <summary>
        /// A character's Luminary Score, as its own client works it out (AchievementInfo "TotalPoints"): the points of every
        /// goal it has completed. Known for characters whose progress is loaded (in the world).
        /// </summary>
        public static uint LuminaryScore(ulong character)
        {
            lock (sync)
                return (uint)achievements.Values.Where(a => IsComplete(character, a)).Sum(a => (long)a.Points);
        }

        public static bool IsComplete(ulong character, uint achievementId)
        {
            lock (sync)
                return achievements.TryGetValue(achievementId, out Achievement a) && IsComplete(character, a);
        }

        /// <summary>Has the character made progress on it (any objective count above 0)?</summary>
        public static bool HasProgress(ulong character, uint achievementId)
        {
            lock (sync)
                return achievements.TryGetValue(achievementId, out Achievement a)
                    && a.Objectives.Any(o => StateOf(character, o, a).Current > 0);
        }

        private static void Set(ulong character, Achievement a, Objective o, byte state, uint current, List<CharacterObjectiveModel> saves)
        {
            if (!progress.TryGetValue(character, out var mine))
                progress[character] = mine = new();
            mine[o.Id] = (state, current);
            saves.Add(new CharacterObjectiveModel { CharacterId = character, ObjectiveId = o.Id, AchievementId = a.Id, State = state, Current = current });
        }

        private static void Save(List<CharacterObjectiveModel> rows)
        {
            if (rows.Count == 0)
                return;
            System.Threading.Tasks.Task.Run(() =>
            {
                try { Db.Characters.SaveObjectives(rows); }
                catch (Exception e) { log.Error(e, "Saving objectives failed."); }
            });
        }
    }
}

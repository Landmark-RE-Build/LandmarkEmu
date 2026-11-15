namespace LandmarkEmulator.WorldServer.Game.Progression
{
    /// <summary>
    /// Custom Journal goals offered by world NPCs (Game.Npc.WorldNpcs). Their records (data/definitions/achievements/
    /// npc-quests.json) are laid out like captured goal 471; with the client's texts loaded they take the live
    /// "Dispatch explode-y mushrooms" goal's text ids so the Journal shows readable copy (<see cref="ApplyNpcQuestTexts"/>).
    /// </summary>
    public static partial class Achievements
    {
        /// <summary>Scout's Errand — defeat 3 Fiery Fungus (Fungus Scout).</summary>
        public const uint ScoutsErrand = 9101;
        public const uint ScoutsErrandObjective = 9111;

        /// <summary>Herbalist's Gift — accept a thank-you (count 1) after the Scout quest.</summary>
        public const uint HerbalistsGift = 9102;
        public const uint HerbalistsGiftObjective = 9112;

        private static readonly HashSet<uint> npcQuestIds = new() { ScoutsErrand, HerbalistsGift };

        private sealed record NpcQuestGoal(uint Id, uint ObjectiveId, uint Required, uint Lumens);

        /// <summary>
        /// The NPC quest goals (data/definitions/progression/npc-quest-goals.json, <see cref="Defs.NpcQuestGoals"/>; until
        /// step S6 of the rework a table here), read once per definition snapshot.
        /// </summary>
        private static NpcQuestGoal[] NpcQuests => DefinitionStore.Derived("L4.Achievements.NpcQuests", () => Defs.NpcQuestGoals.InOrder
            .Select(g => new NpcQuestGoal(g.Id, g.ObjectiveId, g.Required, g.Lumens)).ToArray());

        /// <summary>
        /// The NPC quest goals' texts, called from <see cref="Load"/> after the template is parsed. Their records
        /// (data/definitions/achievements/npc-quests.json) carry the name, description and objective text ids of goal 471,
        /// the layout they are made like (the server's texts without the client's text file). With the client's texts
        /// loaded, the server prefers the live goal whose objective reads "Dispatch explode-y mushrooms", so the Journal
        /// shows readable copy: the template is decoded with the <see cref="AchievementList"/> codec, that goal's name
        /// and description text ids and its first objective's text id are set on the NPC quest goals' records (record +5
        /// and +9, objective +8 on the wire: fixed-size fields, so no offset moves), the template is written again from
        /// the records and parsed again. The search skips the NPC quest goals themselves.
        /// </summary>
        private static void ApplyNpcQuestTexts()
        {
            Achievement textSource = FindByObjectiveText("Dispatch explode-y mushrooms");
            if (textSource == null)
                return;
            List<AchievementRecord> list = AchievementList.FromBytes(template.AsSpan(1).ToArray()).Achievements;
            var byId = new Dictionary<uint, AchievementRecord>();
            foreach (AchievementRecord r in list)
                byId[r.Id] = r;                                    // the last of an id, as Parse indexes them
            uint nameId = textSource.NameId;
            uint descriptionId = byId[textSource.Id].DescriptionId;
            uint objectiveTextId = textSource.Objectives[0].TextId;
            bool patched = false;
            foreach (NpcQuestGoal goal in NpcQuests)
            {
                if (!achievements.TryGetValue(goal.Id, out Achievement a) || a.Objectives.Count == 0)
                    continue;
                AchievementRecord record = byId[goal.Id];
                record.NameId = nameId;
                record.DescriptionId = descriptionId;
                record.Objectives[0].NameId = objectiveTextId;
                patched = true;
            }
            if (patched)
            {
                template = DefinitionPackets.AchievementInitialize(list);
                Parse();
            }
        }

        /// <summary>
        /// The first goal (in template order, the NPC quest goals left out) with an objective whose client text is
        /// <paramref name="text"/>.
        /// </summary>
        private static Achievement FindByObjectiveText(string text)
        {
            string want = text.Trim().ToLowerInvariant();
            foreach (Achievement a in achievements.Values)
            {
                if (npcQuestIds.Contains(a.Id))
                    continue;
                foreach (Objective o in a.Objectives)
                {
                    string t = objectiveText(o.TextId)?.Trim().ToLowerInvariant();
                    if (t == want)
                        return a;
                }
            }
            return null;
        }

        /// <summary>NPC quests stay out of Initialize until offered (objective state ≠ 0).</summary>
        private static bool NpcQuestVisible(ulong character, Achievement a)
        {
            if (!npcQuestIds.Contains(a.Id))
                return true;
            lock (sync)
                return a.Objectives.Any(o => StateOf(character, o, a).State != 0);
        }

        /// <summary>Offer a world-NPC quest: activate objective, AchievementAdd, tracker refresh.</summary>
        public static void OfferNpcQuest(Player session, uint achievementId, uint objectiveId)
        {
            if (!achievements.TryGetValue(achievementId, out Achievement a))
            {
                log.Warn($"OfferNpcQuest: unknown achievement {achievementId}.");
                return;
            }
            var saves = new List<CharacterObjectiveModel>();
            Objective o = a.Objectives.FirstOrDefault(x => x.Id == objectiveId) ?? a.Objectives[0];
            lock (sync)
            {
                var (state, _) = StateOf(session.PlayerGuid, o, a);
                if (state == 2)
                    return;
                if (state == 0)
                {
                    Set(session.PlayerGuid, a, o, 1, 0, saves);
                    session.Send(Activated(a, o));
                }
            }
            Save(saves);
            SendAdd(session, a);
            SendTracker(session);
            log.Info($"{session.CharacterName}: offered NPC quest {achievementId}.");
        }

        public static bool NpcQuestReady(ulong character, uint achievementId, uint objectiveId)
        {
            if (!achievements.TryGetValue(achievementId, out Achievement a))
                return false;
            Objective o = a.Objectives.FirstOrDefault(x => x.Id == objectiveId) ?? a.Objectives.FirstOrDefault();
            if (o == null)
                return false;
            lock (sync)
            {
                var (state, current) = StateOf(character, o, a);
                return state == 2 || current >= Math.Max(o.Required, 1);
            }
        }

        public static void CompleteNpcQuest(Player session, uint achievementId)
        {
            if (!achievements.TryGetValue(achievementId, out Achievement a) || a.Objectives.Count == 0)
                return;
            Objective o = a.Objectives[0];
            if (!IsComplete(session.PlayerGuid, achievementId))
                Progress(session, o.Id, Math.Max(o.Required, 1));
        }

        public static void ResetNpcQuest(Player session, uint achievementId)
        {
            if (!achievements.ContainsKey(achievementId))
                return;
            ResetObjectives(session.PlayerGuid, achievementId, 0);
            log.Info($"{session.CharacterName}: NPC quest {achievementId} reset.");
        }
    }
}

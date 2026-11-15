namespace LandmarkEmulator.WorldServer.Game.Progression
{
    /// <summary>
    /// Goal tiers the live AchievementInitialize capture does not hold (TASKS 5.6, trace/0695/wiki-content-audit.md §3.3,
    /// OPEN-LEADS L42). The capture only lists the goals its player had been given: a tier ("Hunting the Beasts", 150
    /// monsters) arrived from the server only when the tier before it ("They Got In My Way", 10) was complete — the wiki
    /// pages say "Unlocks …" / "Must complete … to unlock", and the client has a message for exactly that:
    /// AchievementAdd (AchievementBase 0x92 sub 2, one achievement record; dispatcher 0.589 FUN_142d92750 / 0.695
    /// FUN_142e30720 case 2 → reader FUN_142d8c370 / FUN_142e2a340 → handler FUN_142d8f4a0 / FUN_142e2d470).
    ///
    /// Each missing tier's goal record is made from the record of the first tier of its line (same layout, subcategory,
    /// parent meta goal and objective text); how each field was found, and how sure each is, is in the tier table's
    /// file, data/definitions/progression/goal-tiers.json (kind <c>goal-tiers</c>, <see cref="Defs.GoalTiers"/>; until
    /// step S6 of the rework it was a table here). The records made this way are data/definitions/achievements/tiers.json
    /// (step S5 replaced the builder that patched them out of the first tiers' records at start-up); the tier table
    /// keeps the line each tier belongs to and the tier that unlocks it.
    /// Three more goals with client text but no record — 576237 Getting Crafty, 576265 Building Block Basics, 576271
    /// Modular Thinking (Getting Started) — are described in Achievements.Tutorial.cs (TASKS 6.57), after 685 in the chain.
    /// </summary>
    public static partial class Achievements
    {
        /// <summary>
        /// One missing tier: its id, the captured record it is made from (<paramref name="Model"/>, the first tier of the
        /// line), the tier that unlocks it, the wiki's count, points and Lumens, extra reward items (recipe, title) and,
        /// when they differ from the model's + offset, the objective text and the name text.
        /// </summary>
        private sealed record Tier(uint Id, uint Model, uint After, uint Required, uint Points, uint Lumens, uint[] Items,
            uint ObjectiveText = 0, uint NameText = 0);

        /// <summary>The missing tiers, by line (<see cref="Defs.GoalTiers"/>, read once per definition snapshot).</summary>
        private static Tier[] Tiers => DefinitionStore.Derived("L4.Achievements.Tiers", () => Defs.GoalTiers.InOrder
            .Select(t => new Tier(t.Id, t.Model, t.After, t.Required, t.Points, t.Lumens, t.Items.ToArray(), t.ObjectiveText, t.NameText))
            .ToArray());

        /// <summary>Tier → the tier that unlocks it.</summary>
        private static Dictionary<uint, uint> TierPredecessors
            => DefinitionStore.Derived("L4.Achievements.TierPredecessors", () => Tiers.ToDictionary(t => t.Id, t => t.After));

        /// <summary>
        /// The tier (or, for the three tutorial goals of Achievements.Tutorial.cs, the goal) that unlocks
        /// <paramref name="id"/>, or 0 for a goal everyone has.
        /// </summary>
        private static uint TierPredecessor(uint id) => TierPredecessors.TryGetValue(id, out uint after) ? after : TutorialPredecessor(id);

        /// <summary>Tier → the tiers its completion adds; child goal → the meta objectives counting it (capture maps).</summary>
        private static Dictionary<uint, List<Achievement>> unlockedByTier = new();
        private static Dictionary<uint, List<uint>> metaObjectivesByChild = new();
        /// <summary>Every objective a capture map names: counted by its child goal's completion, never by text.</summary>
        private static HashSet<uint> mappedObjectives = new();

        /// <summary>Builds the link indexes after every parse.</summary>
        private static void IndexLinks()
        {
            var unlocked = new Dictionary<uint, List<Achievement>>();
            var meta = new Dictionary<uint, List<uint>>();
            var mapped = new HashSet<uint>();
            foreach (Achievement a in achievements.Values.OrderBy(a => a.Id))
            {
                if (a.UnlockedBy != 0)
                {
                    if (!unlocked.TryGetValue(a.UnlockedBy, out var list))
                        unlocked[a.UnlockedBy] = list = new List<Achievement>();
                    list.Add(a);
                }
                foreach ((uint objective, uint child) in a.Map)
                {
                    if (!meta.TryGetValue(child, out var list))
                        meta[child] = list = new List<uint>();
                    list.Add(objective);
                    mapped.Add(objective);
                }
            }
            unlockedByTier = unlocked;
            metaObjectivesByChild = meta;
            mappedObjectives = mapped;
        }

        /// <summary>
        /// Does the character have this goal? Every goal but a tier whose previous tier isn't complete. Call under
        /// <see cref="sync"/>.
        /// </summary>
        private static bool IsAvailable(ulong character, Achievement a)
        {
            // World-NPC quests stay hidden until OfferNpcQuest activates an objective (Achievements.NpcQuests.cs).
            if (!NpcQuestVisible(character, a))
                return false;
            return a.UnlockedBy == 0 || (achievements.TryGetValue(a.UnlockedBy, out Achievement before) && IsComplete(character, before));
        }
    }
}

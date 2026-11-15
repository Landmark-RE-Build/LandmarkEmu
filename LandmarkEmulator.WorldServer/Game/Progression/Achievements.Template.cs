// Achievements.Template.cs: part of the partial class Achievements (main file: Achievements.cs).
//
// The goal definitions: the template (the AchievementInitialize body made from the achievements definitions), read with
// the client's layout and the offsets of every per-character field, the little-endian reader over it, and the
// definition records decoded from it with the AchievementRecord codec (what the per-character copies are written from).

namespace LandmarkEmulator.WorldServer.Game.Progression
{
    public static partial class Achievements
    {
        /// <summary>
        /// Takes the goals of the <c>achievements</c> set (the definition files: the captured AchievementInitialize list,
        /// then the goals the server makes: the dailies, the goal tiers, the advanced tutorial goals and the NPC quest
        /// goals, in the template's order) as the template (AchievementBase sub 3 body: u8 sub, u32 count, the records),
        /// parses it with the client's layout (FUN_142d8bf90 → FUN_142b7ca00 per achievement, FUN_142b95550 per reward
        /// bundle, FUN_142b89710 per objective) and records where each character-specific field sits. With the client's
        /// texts loaded, the NPC quest goals take their texts from a live goal (<see cref="ApplyNpcQuestTexts"/>). Last,
        /// the final template is decoded into the definition records each character's copy is written from
        /// (<see cref="DecodeRecords"/>).
        /// </summary>
        public static void Load(DefinitionSet<AchievementRecord> goals)
        {
            template = DefinitionPackets.AchievementInitialize(goals);
            Parse();
            ApplyNpcQuestTexts();
            DecodeRecords();
            rewardItems = achievements.Values.SelectMany(a => a.Rewards).Select(r => r.Item).ToHashSet();
            log.Info($"{achievements.Count} achievements, {byObjective.Count} objectives ({achievements.Values.Count(a => a.Daily)} daily).");
        }

        /// <summary>Reads <see cref="template"/>: every achievement with the offsets of its per-character fields.</summary>
        private static void Parse()
        {
            achievements.Clear();
            byObjective.Clear();
            objectivesByText = null;
            var r = new Reader(template);
            r.U8(); // sub 3
            uint count = r.U32();
            for (uint i = 0; i < count; i++)
            {
                int recordStart = r.Position;
                var a = new Achievement { Id = r.U32(), RecordStart = recordStart };
                r.U8();
                a.NameId = r.U32();
                r.U32();                                           // description text
                a.StartedOffset = r.Position; r.U64();
                a.CompletedOffset = r.Position; r.U64();
                a.ProgressOffset = r.Position; r.U32();
                RewardBundle(r, a.Rewards, a.RecipientOffsets);
                a.RewardEnd = r.Position;
                uint objectives = r.U32();
                for (uint o = 0; o < objectives; o++)
                {
                    int keyOffset = r.Position;
                    r.U32();                                       // list key (= objective id)
                    var objective = new Objective { Id = r.U32(), KeyOffset = keyOffset };
                    objective.TextId = r.U32();
                    r.U32();                                       // unknown
                    RewardBundle(r, null, a.RecipientOffsets);
                    objective.StateOffset = r.Position; objective.CapturedState = (byte)r.U32();
                    objective.CurrentOffset = r.Position; r.U32();
                    objective.Required = r.U32();
                    r.U32(); r.U32();                              // sort order, unknown
                    r.U32();                                       // unknown
                    r.Skip(16); r.U8(); r.U32();                   // 4 x u32, u8, u32
                    a.Objectives.Add(objective);
                    byObjective[objective.Id] = a;
                }
                r.U32(); r.U32(); r.U32();                         // +0x2258, +0x225c, +0x2260
                a.PointsOffset = r.Position;
                a.Points = r.U32();                                // +0x2264 Luminary Score points
                r.U32();                                           // +0x2268
                r.Skip(1 + 4 + 1 + 10 * 4 + 3);                    // i8, u32, bool, 10 x u32, 3 x bool
                r.Skip(r.U32() * 4);                               // u32 list
                uint hints = r.U32();
                for (uint h = 0; h < hints; h++) { r.U32(); r.Skip(r.U32() * 16); }
                uint mapped = r.U32();                             // u32 → u32 map: meta objective → child goal
                for (uint m = 0; m < mapped; m++)
                    a.Map.Add((r.U32(), r.U32()));
                r.U32();
                a.RecordEnd = r.Position;
                a.Daily = DailyGoals.IsDaily(a.Id);
                a.UnlockedBy = TierPredecessor(a.Id);
                achievements[a.Id] = a;
            }
            if (r.Position != template.Length)
                log.Warn($"Achievement capture: parsed {r.Position} of {template.Length} bytes.");
            IndexLinks();
        }

        /// <summary>
        /// Decodes the final template (after its sub byte) with the <see cref="AchievementList"/> codec into
        /// <see cref="records"/>, one per goal, with the reward bundles that carry a recipient guid (the same bundles
        /// whose offsets <see cref="RewardBundle"/> records). The records are the template's own values, so a record
        /// written back unchanged gives the template's bytes.
        /// </summary>
        private static void DecodeRecords()
        {
            records.Clear();
            foreach (AchievementRecord record in AchievementList.FromBytes(template.AsSpan(1).ToArray()).Achievements)
            {
                var recipients = new List<AchievementRewardBundle>();
                if (record.Reward.RecipientId != 0)
                    recipients.Add(record.Reward);
                foreach (AchievementObjective objective in record.Objectives)
                    if (objective.Reward.RecipientId != 0)
                        recipients.Add(objective.Reward);
                records[record.Id] = new GoalRecord(record, recipients);
            }
        }

        /// <summary>
        /// Reward bundle (FUN_142b95550; fields named in Model.Shared.RewardBundle): bool, u32 coins, currency map
        /// {u32, u32}, u32 experience, 2 x u32, u64, 5 x u32, u64, u64 recipient, u32 icon, u32 name text, entries, u32.
        /// Entries are {u32 type} + the type's reader (vtable +0x78; factory FUN_143ac8420), all starting with the
        /// base FUN_143ac4130: bool, 6 x u32 (icon, ?, name text, count, item id, ?), string, u32, bool, 2 x u32.
        /// </summary>
        private static void RewardBundle(Reader r, List<(uint, uint)> items, List<int> recipients)
        {
            r.U8(); r.U32(); r.Skip(r.U32() * 8);
            r.Skip(3 * 4 + 8 + 5 * 4 + 8);
            int recipientAt = r.Position;
            if (r.U64() != 0)                                      // u64 recipient
                recipients.Add(recipientAt);
            r.Skip(2 * 4);                                         // icon, name text
            uint entries = r.U32();
            for (uint e = 0; e < entries; e++)
            {
                uint type = r.U32();
                r.U8();
                uint[] v = { r.U32(), r.U32(), r.U32(), r.U32(), r.U32(), r.U32() };
                r.Skip(r.U32());                                   // string
                r.U32(); r.U8(); r.U32(); r.U32();
                if (type is 6 or 7 or 8 or 10 or 0xe or 0x16 or 0x19)
                    r.U32();                                       // types with one extra u32 (QuestAdd, Recipe, ...)
                if (type == 1 && v[4] != 0)
                    items?.Add((v[4], v[3]));
            }
            r.U32();
        }

        /// <summary>Little-endian cursor over the template.</summary>
        private sealed class Reader
        {
            private readonly byte[] data;
            public int Position { get; private set; }
            public Reader(byte[] data) => this.data = data;
            public byte U8() => data[Position++];
            public uint U32() { uint v = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(Position)); Position += 4; return v; }
            public ulong U64() { ulong v = BinaryPrimitives.ReadUInt64LittleEndian(data.AsSpan(Position)); Position += 8; return v; }
            public void Skip(long n) => Position += (int)n;
        }
    }
}

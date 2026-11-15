// AchievementsCodecTests.cs: the goal definition codec (rewrite step S2, docs/refactor-plan.md, "Static data") proven
// on the captured AchievementInitialize list and on the server's goal template golden.

namespace LandmarkEmulator.Tests.Definitions.Codecs
{
    /// <summary>
    /// <see cref="AchievementList"/> and its records (<see cref="AchievementRecord"/>, <see cref="AchievementObjective"/>,
    /// <see cref="AchievementRewardBundle"/>, <see cref="AchievementRewardEntry"/>, ...): every captured record reads with
    /// nothing left over and writes back byte for byte, on its own, as part of the list, and after a JSON round trip.
    /// The same holds for the goal template the server builds today (the captured list plus the server-made goals,
    /// the S0 golden), and the codec agrees with the server's own goal parser on every id, text id, count and
    /// per-character field offset it records. Read-only: no game state is touched.
    /// </summary>
    public sealed class AchievementsCodecTests
    {
        /// <summary>The AchievementBase opcode (u16, little-endian) and the Initialize sub at the start of the dump.</summary>
        private const ushort Opcode = 0x0092;
        private const byte InitializeSub = 3;

        private static byte[] Dump()
            => File.ReadAllBytes(PacketDumps.PathOf("71-AchievementBase"));

        /// <summary>The codec's body in the dump: after the u16 opcode and the u8 sub.</summary>
        private static byte[] DumpBody()
        {
            byte[] dump = Dump();
            Assert.Equal(Opcode, BitConverter.ToUInt16(dump, 0));
            Assert.Equal(InitializeSub, dump[2]);
            return dump[3..];
        }

        /// <summary>The S0 golden of the goal template after Achievements.Load (u8 sub, then the list), read only.</summary>
        private static byte[] TemplateGolden()
        {
            string path = Path.Combine(Golden.Folder, "Definitions", "Achievements", "Template.hex");
            byte[] template = Golden.ParseBlocks(File.ReadAllText(path), path, packets: false)[0];
            Assert.Equal(InitializeSub, template[0]);
            return template;
        }

        /// <summary>A record's place in the body it was read from.</summary>
        private sealed record Slice(int Start, int End, AchievementRecord Record);

        /// <summary>Reads the list framing record by record, keeping where each record starts and ends.</summary>
        private static List<Slice> Slices(byte[] body)
        {
            var reader = new GamePacketReader(body);
            uint count = reader.ReadUInt();
            var slices = new List<Slice>();
            for (uint i = 0; i < count; i++)
            {
                int start = Position(reader);
                var record = new AchievementRecord();
                record.Read(reader);
                slices.Add(new Slice(start, Position(reader), record));
            }
            Assert.Equal(0u, reader.BytesRemaining);
            return slices;
        }

        private static int Position(GamePacketReader reader) => (int)(reader.TotalBytes - reader.BytesRemaining);

        private static byte[] Bytes(IWritable value) => GamePacketWriter.Build(value.Write);

        private static AchievementList ReadList(byte[] body)
        {
            var reader = new GamePacketReader(body);
            var list = new AchievementList();
            list.Read(reader);
            Assert.Equal(0u, reader.BytesRemaining);
            return list;
        }

        // ---- the captured list ----------------------------------------------------------------------------------

        [Fact]
        public void TheCapturedList_ReadsWithNothingLeftOver_AndWritesBackByteForByte()
        {
            byte[] body = DumpBody();
            AchievementList list = ReadList(body);
            Assert.Equal(898, list.Achievements.Count);
            Assert.Equal(list.Achievements.Count, list.Achievements.Select(a => a.Id).Distinct().Count());
            Assert.Equal(body, Bytes(list));
        }

        [Fact]
        public void TheCapturedList_HasTheShapeTheServerParserReports()
        {
            List<AchievementRecord> records = ReadList(DumpBody()).Achievements;
            List<AchievementRewardBundle> bundles = records.Select(r => r.Reward)
                .Concat(records.SelectMany(r => r.Objectives).Select(o => o.Reward)).ToList();
            Assert.Equal(1191, records.Sum(r => r.Objectives.Count));
            Assert.Equal(2089, bundles.Count);
            Assert.Equal(1946, bundles.Count(b => b.Entries.Count == 0));
            Assert.Equal(183, bundles.Sum(b => b.Entries.Count));
            Assert.All(bundles.SelectMany(b => b.Entries), e => Assert.Equal(AchievementRewardEntry.ItemType, e.Type));
            Assert.All(records.SelectMany(r => r.Objectives), o => Assert.Equal(o.ObjectiveId, o.Key));
            Assert.All(records, r => Assert.True(float.IsFinite(r.Progress), $"achievement {r.Id}: progress {r.Progress}"));
        }

        [Fact]
        public void EveryCapturedRecord_ReadFromItsOwnBytes_WritesThemBack_DirectlyAndThroughJson()
        {
            byte[] body = DumpBody();
            List<Slice> slices = Slices(body);
            Assert.Equal(898, slices.Count);
            Assert.Equal(body.Length, slices[^1].End);
            for (int i = 0; i < slices.Count; i++)
                AssertRecordRoundTrips(body, slices[i], i);
        }

        [Fact]
        public void TheCapturedList_SurvivesAJsonRoundTrip()
        {
            byte[] body = DumpBody();
            AchievementList viaJson = DefinitionJson.RoundTrip(ReadList(body), DefinitionJson.Options);
            Assert.Equal(body, Bytes(viaJson));
        }

        private static void AssertRecordRoundTrips(byte[] body, Slice slice, int index)
        {
            byte[] own = body[slice.Start..slice.End];
            var reader = new GamePacketReader(own);
            var record = new AchievementRecord();
            record.Read(reader);
            string label = $"record {index} (id {record.Id})";
            Assert.True(reader.BytesRemaining == 0, $"{label}: {reader.BytesRemaining} bytes left over");
            Assert.True(own.AsSpan().SequenceEqual(Bytes(record)), $"{label}: Write differs from the captured bytes");
            AchievementRecord viaJson = DefinitionJson.RoundTrip(record, DefinitionJson.Options);
            Assert.True(own.AsSpan().SequenceEqual(Bytes(viaJson)), $"{label}: Write differs after a JSON round trip");
        }

        // ---- the server's goal template (S0 golden: captured list + server-made goals) ----------------------------

        [Fact]
        public void TheServerTemplate_CapturedAndServerMadeGoals_RoundTripsRecordByRecordAndThroughJson()
        {
            byte[] body = TemplateGolden()[1..];
            AchievementList list = ReadList(body);
            Assert.Equal(960, list.Achievements.Count);
            Assert.Equal(body, Bytes(list));
            Assert.Equal(body, Bytes(DefinitionJson.RoundTrip(list, DefinitionJson.Options)));
            List<Slice> slices = Slices(body);
            for (int i = 0; i < slices.Count; i++)
                AssertRecordRoundTrips(body, slices[i], i);
        }

        [Fact]
        public void TheServerTemplate_StartsWithTheCapturedList()
        {
            byte[] captured = DumpBody();
            byte[] template = TemplateGolden()[1..];
            // Same records first (the count differs: the server appends its own goals).
            Assert.True(template.AsSpan(4, captured.Length - 4).SequenceEqual(captured.AsSpan(4)));
        }

        /// <summary>
        /// The codec's records agree with the goal table the server's own parser builds (S0 golden Records.txt: ids,
        /// text ids, points, objectives, required-achievement map, reward items and every per-character field offset
        /// into the template). Offsets there count from the template's sub byte, so a list offset is one less.
        /// </summary>
        [Fact]
        public void TheCodec_AgreesWithTheServerGoalTable_OnEveryFieldAndOffset()
        {
            byte[] template = TemplateGolden();
            List<Slice> slices = Slices(template[1..]);
            Dictionary<uint, JsonElement> table = GoalTable();
            Assert.Equal(slices.Count, table.Count);
            foreach (Slice slice in slices)
            {
                AchievementRecord a = slice.Record;
                JsonElement g = table[a.Id];
                string label = $"achievement {a.Id}";
                int start = slice.Start + 1;
                Assert.True(start == g.GetProperty("RecordStart").GetInt32(), $"{label}: RecordStart");
                Assert.True(slice.End + 1 == g.GetProperty("RecordEnd").GetInt32(), $"{label}: RecordEnd");
                Assert.True(a.NameId == g.GetProperty("NameId").GetUInt32(), $"{label}: NameId");
                Assert.True(a.Points == g.GetProperty("Points").GetUInt32(), $"{label}: Points");
                Assert.True(start + 13 == g.GetProperty("StartedOffset").GetInt32(), $"{label}: StartedOffset");
                Assert.True(start + 21 == g.GetProperty("CompletedOffset").GetInt32(), $"{label}: CompletedOffset");
                Assert.True(start + 29 == g.GetProperty("ProgressOffset").GetInt32(), $"{label}: ProgressOffset");

                int bundleAt = start + 33;
                var recipients = new List<int>();
                AddRecipient(recipients, a.Reward, bundleAt);
                int rewardEnd = bundleAt + Bytes(a.Reward).Length;
                Assert.True(rewardEnd == g.GetProperty("RewardEnd").GetInt32(), $"{label}: RewardEnd");

                JsonElement[] objectives = g.GetProperty("Objectives").EnumerateArray().ToArray();
                Assert.True(a.Objectives.Count == objectives.Length, $"{label}: objective count");
                int at = rewardEnd + 4;
                for (int o = 0; o < objectives.Length; o++)
                {
                    AchievementObjective mine = a.Objectives[o];
                    JsonElement theirs = objectives[o];
                    string olabel = $"{label} objective {o}";
                    int state = at + 16 + Bytes(mine.Reward).Length;
                    Assert.True(at == theirs.GetProperty("KeyOffset").GetInt32(), $"{olabel}: KeyOffset");
                    Assert.True(state == theirs.GetProperty("StateOffset").GetInt32(), $"{olabel}: StateOffset");
                    Assert.True(state + 4 == theirs.GetProperty("CurrentOffset").GetInt32(), $"{olabel}: CurrentOffset");
                    Assert.True(mine.ObjectiveId == theirs.GetProperty("Id").GetUInt32(), $"{olabel}: Id");
                    Assert.True(mine.NameId == theirs.GetProperty("TextId").GetUInt32(), $"{olabel}: TextId");
                    Assert.True(mine.Total == theirs.GetProperty("Required").GetUInt32(), $"{olabel}: Required");
                    Assert.True((byte)mine.Status == theirs.GetProperty("CapturedState").GetByte(), $"{olabel}: CapturedState");
                    AddRecipient(recipients, mine.Reward, at + 16);
                    at += Bytes(mine).Length;
                }
                Assert.True(at + 12 == g.GetProperty("PointsOffset").GetInt32(), $"{label}: PointsOffset");
                Assert.Equal(g.GetProperty("RecipientOffsets").EnumerateArray().Select(e => e.GetInt32()), recipients);

                Assert.Equal(
                    g.GetProperty("Map").EnumerateArray().Select(m => (m.GetProperty("Objective").GetUInt32(), m.GetProperty("Child").GetUInt32())),
                    a.RequiredAchievements.Select(m => (m.ObjectiveId, m.AchievementId)));
                Assert.Equal(
                    g.GetProperty("Rewards").EnumerateArray().Select(r => (r.GetProperty("Item").GetUInt32(), r.GetProperty("Count").GetUInt32())),
                    a.Reward.Entries.Where(e => e.Type == AchievementRewardEntry.ItemType && e.ItemDefinitionId != 0)
                        .Select(e => (e.ItemDefinitionId, e.Count)));
            }
        }

        /// <summary>Where the server's parser records a bundle's recipient guid: only where the template has one.</summary>
        private static void AddRecipient(List<int> recipients, AchievementRewardBundle bundle, int bundleAt)
        {
            if (bundle.RecipientId == 0)
                return;
            // bool, u32 coins, u32 count + 8 per currency, 3 x u32, u64, 5 x u32, u64, then the recipient.
            recipients.Add(bundleAt + 1 + 4 + 4 + 8 * bundle.Currencies.Count + 3 * 4 + 8 + 5 * 4 + 8);
        }

        /// <summary>The goal table of the S0 golden Records.txt (the JSON object between its header and the item line).</summary>
        private static Dictionary<uint, JsonElement> GoalTable()
        {
            string[] lines = File.ReadAllText(Path.Combine(Golden.Folder, "Definitions", "Achievements", "Records.txt"))
                .Replace("\r\n", "\n").Split('\n');
            int open = Array.IndexOf(lines, "{");
            int close = Array.IndexOf(lines, "}", open);
            Assert.True(open >= 0 && close > open, "Records.txt: goal table not found");
            using JsonDocument doc = JsonDocument.Parse(string.Join("\n", lines[open..(close + 1)]));
            return doc.RootElement.EnumerateObject().ToDictionary(p => uint.Parse(p.Name, CultureInfo.InvariantCulture), p => p.Value.Clone());
        }

        // ---- refusals and the entry types the capture does not hold ------------------------------------------------

        [Fact]
        public void ATruncatedRecord_Throws_InsteadOfReadingDefaults()
        {
            byte[] body = DumpBody();
            Slice first = Slices(body)[0];
            byte[] own = body[first.Start..first.End];
            foreach (int length in new[] { 0, 3, 40, own.Length / 2, own.Length - 1 })
            {
                bool threw = false;
                try
                {
                    new AchievementRecord().Read(new GamePacketReader(own[..length]));
                }
                catch (Exception e) when (e is EndOfStreamException or ArgumentException)
                {
                    threw = true;   // the reader's two short-input errors (bounded ReadBytes / unchecked GetDataBits)
                }
                Assert.True(threw, $"{length} of {own.Length} bytes: read without an error");
            }
        }

        [Fact]
        public void AnEntryTypeWithTheExtraU32_RoundTrips_AndOneWithoutRefusesAValueThere()
        {
            var recipe = new AchievementRewardEntry { Type = 0x0E, IconId = 7, NameTextId = 8, Count = 1, Unknown68 = 4242 };
            byte[] bytes = Bytes(recipe);
            Assert.Equal(4 + 42 + 4, bytes.Length);
            var reader = new GamePacketReader(bytes);
            var back = new AchievementRewardEntry();
            back.Read(reader);
            Assert.Equal(0u, reader.BytesRemaining);
            Assert.Equal(4242u, back.Unknown68);
            Assert.Equal(bytes, Bytes(DefinitionJson.RoundTrip(back, DefinitionJson.Options)));

            Assert.Equal(4 + 42, Bytes(new AchievementRewardEntry { Type = 3 }).Length);
            Assert.Throws<InvalidDataException>(() => Bytes(new AchievementRewardEntry { Type = 3, Unknown68 = 1 }));
        }

        [Fact]
        public void AnUndecodedEntryType_OrABundleWithItemData_IsRefused()
        {
            byte[] unknownType = GamePacketWriter.Build(w => { w.Write(2u); w.WriteBytes(new byte[42]); });
            Assert.Throws<InvalidDataException>(() => new AchievementRewardEntry().Read(new GamePacketReader(unknownType)));
            Assert.Throws<InvalidDataException>(() => Bytes(new AchievementRewardEntry { Type = 2 }));

            var withItemData = new AchievementRewardBundle { IncludeItemData = true, Entries = { new AchievementRewardEntry() } };
            Assert.Throws<InvalidDataException>(() => Bytes(withItemData));
            byte[] wire = Bytes(new AchievementRewardBundle { Entries = { new AchievementRewardEntry() } });
            wire[0] = 1; // IncludeItemData
            Assert.Throws<InvalidDataException>(() => new AchievementRewardBundle().Read(new GamePacketReader(wire)));
        }

        [Fact]
        public void ANewRecord_HasTheValuesEveryCapturedRecordShares()
        {
            byte[] fresh = Bytes(new AchievementRecord());
            var reader = new GamePacketReader(fresh);
            var back = new AchievementRecord();
            back.Read(reader);
            Assert.Equal(0u, reader.BytesRemaining);
            Assert.Equal(4u, back.VisibilityType);
            Assert.Equal(uint.MaxValue, back.Reward.IconId);
            Assert.Equal(uint.MaxValue, back.Reward.NameTextId);
        }
    }
}

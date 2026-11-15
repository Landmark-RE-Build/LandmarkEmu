namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Data-driven checks over every packet model (IReadable / IWritable) in the protocol project, the world server and
    /// the shared library:
    /// write → read → write gives the same bytes and consumes them exactly (both-way models), a populated model writes
    /// (S→C models), and a client model never hangs or allocates without bound on hostile input (C→S models).
    /// <para>The lists a lane extends live in its own part file, <c>ModelRoundTripTests.&lt;lane&gt;.cs</c> (Phase 4 core
    /// step 2; tools/refactor/lane_check.py lets only that lane add or change it): <c>&lt;lane&gt;Lenient</c>, its lenient
    /// models (<see cref="AShortBody_WritesBackExactlyWhatItsReadConsumed"/>), and <c>&lt;lane&gt;NeedFields</c>, its
    /// models whose default instance cannot be written (<see cref="DefaultInstance_RoundTrips"/>). This file holds the
    /// core's.</para>
    /// </summary>
    public partial class ModelRoundTripTests
    {
        private static readonly Assembly[] Assemblies =
        {
            ProtocolAssembly.Assembly,                    // LandmarkEmulator.Protocol (the zone packet models)
            typeof(WorldSession).Assembly,                // LandmarkEmulator.WorldServer
            typeof(GamePacketReader).Assembly,            // LandmarkEmulator.Shared
            typeof(LandmarkEmulator.Gateway.Network.Message.ClientProtocol).Assembly,   // LandmarkEmulator.Gateway
            typeof(LandmarkEmulator.AuthServer.Network.Message.AuthMessageAttribute).Assembly,   // LandmarkEmulator.AuthServer (login)
        };

        private static IEnumerable<Type> Models(Func<Type, bool> filter)
            => Assemblies.SelectMany(a => a.GetTypes())
                .Where(t => t.IsClass && !t.IsAbstract && !t.ContainsGenericParameters
                    && t.GetConstructor(Type.EmptyTypes) != null && filter(t))
                .OrderBy(t => t.FullName, StringComparer.Ordinal);

        private static bool IsReadable(Type t) => typeof(IReadable).IsAssignableFrom(t);
        private static bool IsWritable(Type t) => typeof(IWritable).IsAssignableFrom(t);

        public static IEnumerable<object[]> BothWays => Models(t => IsReadable(t) && IsWritable(t)).Select(t => new object[] { t });
        public static IEnumerable<object[]> WriteOnly => Models(t => IsWritable(t) && !IsReadable(t)).Select(t => new object[] { t });
        public static IEnumerable<object[]> ReadOnly => Models(t => IsReadable(t) && !IsWritable(t)).Select(t => new object[] { t });
        public static IEnumerable<object[]> AllReadable => Models(IsReadable).Select(t => new object[] { t });

        /// <summary>
        /// Models whose read and write may not be mirror images, with the reason. Empty since 2026-10-18 (every model the
        /// client has is modelled both ways: the character select friends list, the quest / palette / acquaintance /
        /// mission lists of SendSelfToClient, the login replies; capture-only parsing lives in LandmarkEmulator.Parser
        /// CaptureReading, and a SendSelf capture reads with Read since rewrite step W3.2). A model added here skips the
        /// round trips: build it instead.
        /// </summary>
        private static readonly Dictionary<string, string> NotSymmetric = new();

        /// <summary>
        /// Fields with a fixed element count or a decoded type on the wire, put back after the populator filled them; then
        /// the same for every record the model holds, however deep (a record-typed property or field, or a list of
        /// records), so a model that carries records (AchievementAdd's goal record, AchievementInitialize's list) gets the
        /// fix-ups of its records without a line of its own here.
        /// </summary>
        internal static void FixUp(object model) => FixUp(model, new HashSet<object>(ReferenceEqualityComparer.Instance), 0);

        /// <summary>A full movement body for the models that carry one (<see cref="FixUp(object)"/>).</summary>
        private static readonly byte[] PopulatedMovement
            = MovementFrame.Full(7, new Vector3(1.5f, 2.5f, -3.5f), Quaternion.Identity, new Vector3(0f, 0f, 1f)).Bytes;

        private static void FixUp(object model, HashSet<object> seen, int depth)
        {
            if (model == null || depth > 16 || !seen.Add(model))
                return;
            // Twelve containers, always (the reader reads 12 {u32, bool}; WorldSession.SendSelf sets entries by index).
            if (model is SendSelfToClient.InventoryData inventory)
                inventory.Containers = new SendSelfToClient.InventoryData().Containers;
            // The goal definition records (Records/Definitions/Achievements): a reward entry's u32 type picks its reader,
            // and the codec refuses the types whose reader is not decoded. Give every populated entry a decoded type that
            // carries every header field plus the extra u32 (0x0E Recipe), so all populated fields still round-trip.
            if (model is AchievementRewardEntry entry)
                entry.Type = 0x0E;
            // A movement body has no length in front: Read finds its end by the client's layout (Protocol/Movement,
            // MovementFrame.Read), so the populator's three bytes become a real full body (rewrite step W3.3).
            if (model is PlayerUpdatePosition position)
                position.Movement = PopulatedMovement;
            if (model is PlayerUpdateLightweightToFullPc full)
                full.Movement = PopulatedMovement;
            // A populated model is a full one: Truncated (and a model's own *Truncated flag) says what a Read saw, and the
            // populator sets every settable bool, the protected and private ones included.
            foreach (PropertyInfo flag in model.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.PropertyType == typeof(bool) && p.Name.EndsWith("Truncated", StringComparison.Ordinal)))
                flag.GetSetMethod(true)?.Invoke(model, new object[] { false });

            // The records inside: public properties and fields of a class type from the server's own assemblies, and the
            // elements of a list of them (the SendSelfToClient inventory block, an AchievementList's goals, a goal's reward
            // bundle and objectives, a bundle's entries, and whatever later models hold).
            Type type = model.GetType();
            IEnumerable<(Type Type, Func<object> Get)> members = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .Select(p => (p.PropertyType, (Func<object>)(() => p.GetValue(model))))
                .Concat(type.GetFields(BindingFlags.Public | BindingFlags.Instance)
                    .Select(f => (f.FieldType, (Func<object>)(() => f.GetValue(model)))));
            foreach ((Type memberType, Func<object> get) in members)
            {
                if (memberType == typeof(string) || memberType.IsValueType || memberType == typeof(byte[]))
                    continue;
                object value;
                try
                {
                    value = get();
                }
                catch (TargetInvocationException)
                {
                    continue;       // a computed property that needs state the populator does not set
                }
                if (IsRecord(value))
                    FixUp(value, seen, depth + 1);
                else if (value is IEnumerable items and not string)
                {
                    foreach (object item in items)
                        if (IsRecord(item))
                            FixUp(item, seen, depth + 1);
                }
            }
        }

        /// <summary>A record the fix-ups walk into: an object of a class (not a collection) from the server's own assemblies.</summary>
        private static bool IsRecord(object value)
            => value != null && value is not IEnumerable && value.GetType().IsClass
                && value.GetType().Namespace?.StartsWith("LandmarkEmulator", StringComparison.Ordinal) == true;

        /// <summary>
        /// A model that holds goal records the way AchievementAdd (one record) and AchievementInitialize (a list) do: the
        /// fix-ups reach its records, so a populated one round-trips. Without the walk into nested records its reward
        /// entries keep the populator's types, which the codec refuses.
        /// </summary>
        [Fact]
        public void FixUp_ReachesTheRecordsAModelHolds()
        {
            var first = (NestedGoalRecords)new Populator().Fill(new NestedGoalRecords());
            Assert.NotEmpty(first.Records);
            FixUp(first);
            Assert.All(first.Records.Prepend(first.Record).SelectMany(r => r.Reward.Entries.Concat(
                r.Objectives.SelectMany(o => o.Reward.Entries))), e => Assert.Equal(0x0Eu, e.Type));
            byte[] written = Wire.Write(first);
            var second = new NestedGoalRecords();
            var reader = new GamePacketReader(written);
            second.Read(reader);
            Assert.Equal(0u, reader.BytesRemaining);
            Assert.Equal(written, Wire.Write(second));
        }

        /// <summary>The shape of AchievementAdd / AchievementInitialize for <see cref="FixUp_ReachesTheRecordsAModelHolds"/>
        /// (a test type: not in the scanned assemblies, so the theories do not pick it up).</summary>
        private sealed class NestedGoalRecords : IReadable, IWritable
        {
            public AchievementRecord Record { get; set; } = new();
            public List<AchievementRecord> Records { get; set; } = new();

            public void Read(GamePacketReader reader)
            {
                Record = new AchievementRecord();
                Record.Read(reader);
                uint n = reader.ReadU32();
                Records = new List<AchievementRecord>();
                for (uint i = 0; i < n; i++)
                {
                    var record = new AchievementRecord();
                    record.Read(reader);
                    Records.Add(record);
                }
            }

            public void Write(GamePacketWriter writer)
            {
                Record.Write(writer);
                writer.WriteU32((uint)Records.Count);
                foreach (AchievementRecord record in Records)
                    record.Write(writer);
            }
        }

        /// <summary>
        /// The lanes' lists by suffix (see the class summary): every static <c>string[]</c> field of this class whose name is
        /// a lane (or <c>Core</c>) followed by <paramref name="suffix"/>, as (list, model) pairs.
        /// </summary>
        private static List<(string List, string Model)> Listed(string suffix)
            => typeof(ModelRoundTripTests).GetFields(BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(string[]) && f.Name.EndsWith(suffix, StringComparison.Ordinal))
                .OrderBy(f => f.Name, StringComparer.Ordinal)
                .SelectMany(f => ((string[])f.GetValue(null)).Select(m => (f.Name, m))).ToList();

        /// <summary>The core's models whose default instance cannot be written: their strings default to null.</summary>
        private static readonly string[] CoreNeedFields = { "ContinentDefinition" };

        /// <summary>
        /// How many zone models <see cref="AShortBody_WritesBackExactlyWhatItsReadConsumed"/> at least populates and
        /// checks (Phase 4 core step 2: 320). A model whose populate step throws fails that test by name instead of
        /// being skipped, so the count only falls when models are deleted; lower the floor then, in the same commit.
        /// </summary>
        private const int ShortBodyFloor = 320;

        /// <summary>
        /// Every lane list names real models, each once: a name that is no scanned model type is a typo or a deleted
        /// model (take it off), a name in two lists has two owners.
        /// </summary>
        [Fact]
        public void TheLanesLists_NameModelsOnce()
        {
            HashSet<string> models = Models(t => IsReadable(t) || IsWritable(t)).Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
            foreach (string suffix in new[] { "Lenient", "NeedFields" })
            {
                List<(string List, string Model)> listed = Listed(suffix);
                Assert.True(listed.Count > 0, $"no *{suffix} list");
                Assert.Empty(listed.Where(l => !models.Contains(l.Model)).Select(l => $"{l.List}: {l.Model}"));
                Assert.Empty(listed.GroupBy(l => l.Model).Where(g => g.Count() > 1).Select(g => $"{g.Key}: {string.Join(", ", g.Select(l => l.List))}"));
            }
        }

        /// <summary>
        /// A lenient model writes back exactly what its Read consumed when the body was short: every prefix of a
        /// populated model's bytes is read; where the read flags the body as short, Write must give the bytes the read
        /// took (the Tail, plus any field read before the body ran out), never the defaults of the fields it skipped.
        /// A full body is unchanged (the round trips above). The forwarding paths send <see cref="ZoneMessage.Source"/>,
        /// so this is about the parser and the conformance step, which re-encode what they read.
        /// <para>The lenient models are exactly the lanes' <c>&lt;lane&gt;Lenient</c> lists (Phase 4 core step 2): a model
        /// whose Read flags a short body must be listed by its lane, and a listed one must still flag it (a lenient model
        /// that turned strict is reported). A model whose populate step throws is a failure naming it, never skipped; at
        /// least <see cref="ShortBodyFloor"/> models are checked.</para>
        /// </summary>
        [Fact]
        public void AShortBody_WritesBackExactlyWhatItsReadConsumed()
        {
            var failures = new List<string>();
            var shortReads = new HashSet<string>(StringComparer.Ordinal);
            int populated = 0;
            foreach (Type type in Models(t => typeof(ZoneMessage).IsAssignableFrom(t)))
            {
                if (NotSymmetric.ContainsKey(type.Name))
                    continue;
                byte[] full;
                try
                {
                    var model = (IWritable)new Populator().Fill(Activator.CreateInstance(type));
                    FixUp(model);
                    full = Wire.Write(model);
                }
                catch (Exception e)
                {
                    // Was skipped without a trace (review of wave B, L3): a model the populator cannot fill and write.
                    failures.Add($"{type.Name}: the populated model does not write ({e.GetType().Name}: {e.Message})");
                    continue;
                }
                populated++;
                PropertyInfo[] flags = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => p.PropertyType == typeof(bool) && p.Name.EndsWith("Truncated", StringComparison.Ordinal)).ToArray();
                for (int n = 0; n < Math.Min(full.Length, 512); n++)
                {
                    byte[] body = full[..n];
                    var read = (ZoneMessage)Activator.CreateInstance(type);
                    var reader = new GamePacketReader(body);
                    try
                    {
                        read.Read(reader);
                    }
                    catch (Exception)
                    {
                        continue;       // a strict read: the dispatcher drops the packet
                    }
                    if (!flags.Any(p => (bool)p.GetValue(read)))
                        continue;
                    shortReads.Add(type.Name);
                    byte[] consumed = body[..(int)(body.Length - reader.BytesRemaining)];
                    byte[] again = Wire.Write(read);
                    if (!again.AsSpan().SequenceEqual(consumed))
                        failures.Add($"{type.Name}: read {Wire.Show(consumed)}, wrote {Wire.Show(again)}");
                }
            }
            Assert.True(failures.Count == 0, string.Join("\n", failures.Take(30)));
            Assert.True(populated >= ShortBodyFloor, $"{populated} models checked, fewer than {ShortBodyFloor}");
            List<(string List, string Model)> lenient = Listed("Lenient");
            Assert.Empty(lenient.Where(l => !shortReads.Contains(l.Model)).Select(l => $"{l.List}: {l.Model} no longer reads a short body"));
            HashSet<string> listed = lenient.Select(l => l.Model).ToHashSet(StringComparer.Ordinal);
            Assert.Empty(shortReads.Where(m => !listed.Contains(m)).OrderBy(m => m, StringComparer.Ordinal)
                .Select(m => $"{m}: reads a short body leniently; list it in its lane's ModelRoundTripTests.<lane>.cs"));
        }

        [Theory]
        [MemberData(nameof(BothWays))]
        public void WriteReadWrite_GivesTheSameBytes(Type type)
        {
            Skip.If(NotSymmetric.TryGetValue(type.Name, out string why), why);
            var first = (IWritable)new Populator().Fill(Activator.CreateInstance(type));
            FixUp(first);
            byte[] written = Wire.Write(first);

            var second = (IReadable)Activator.CreateInstance(type);
            var reader = new GamePacketReader(written);
            second.Read(reader);
            Assert.Equal(0u, reader.BytesRemaining, $"{type.Name}: read left {reader.BytesRemaining} of {written.Length} bytes "
                + $"({Wire.Show(written)})");

            byte[] again = Wire.Write((IWritable)second);
            Assert.Equal(written, again, $"{type.Name}: the second write differs");
        }

        [Theory]
        [MemberData(nameof(BothWays))]
        public void DefaultInstance_RoundTrips(Type type)
        {
            Skip.If(NotSymmetric.TryGetValue(type.Name, out string why), why);
            var first = (IWritable)Activator.CreateInstance(type);
            byte[] written;
            bool needsFields = Listed("NeedFields").Any(l => l.Model == type.Name);
            try
            {
                written = Wire.Write(first);
            }
            catch (Exception e) when (needsFields && e is NullReferenceException or ArgumentNullException)
            {
                // A listed model whose fields must be set first (strings default null): nothing to round-trip. An unlisted
                // one fails here (it was skipped without a trace before Phase 4 core step 2).
                return;
            }
            Assert.False(needsFields, $"{type.Name}: listed in a *NeedFields list, but its default instance writes; take it off");
            var second = (IReadable)Activator.CreateInstance(type);
            var reader = new GamePacketReader(written);
            second.Read(reader);
            Assert.Equal(0u, reader.BytesRemaining, $"{type.Name}: read left {reader.BytesRemaining} of {written.Length} bytes");
            Assert.Equal(written, Wire.Write((IWritable)second), $"{type.Name}: the second write differs");
        }

        [Theory]
        [MemberData(nameof(WriteOnly))]
        public void PopulatedServerModel_Writes(Type type)
        {
            Skip.If(NotSymmetric.TryGetValue(type.Name, out string why), why);
            var model = (IWritable)new Populator().Fill(Activator.CreateInstance(type));
            byte[] written = Wire.Write(model);
            Assert.True(written.Length >= 0);
        }

        /// <summary>
        /// Hostile input: random bytes, all-0xFF (every count 4 billion) and nothing at all. A client packet may fail to
        /// read (the dispatcher logs it), but it must not hang the world thread or allocate without bound.
        /// </summary>
        [Theory]
        [MemberData(nameof(AllReadable))]
        public void ClientModel_SurvivesHostileInput(Type type)
        {
            var inputs = new List<byte[]> { Array.Empty<byte>(), Enumerable.Repeat((byte)0xFF, 64).ToArray(),
                Enumerable.Repeat((byte)0x7F, 64).ToArray() };
            var random = new Random(type.FullName!.Length * 7919);
            for (int i = 0; i < 6; i++)
            {
                var data = new byte[random.Next(1, 96)];
                random.NextBytes(data);
                inputs.Add(data);
            }
            foreach (byte[] input in inputs)
            {
                Task<(Exception Error, long Allocated)> run = Task.Run(() =>
                {
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    try
                    {
                        var model = (IReadable)Activator.CreateInstance(type);
                        model.Read(new GamePacketReader(input));
                        return ((Exception)null, GC.GetAllocatedBytesForCurrentThread() - before);
                    }
                    catch (Exception e)
                    {
                        return (e, GC.GetAllocatedBytesForCurrentThread() - before);
                    }
                });
                Assert.True(run.Wait(TimeSpan.FromSeconds(5)), $"{type.Name}: Read hung on {Wire.Show(input)}");
                // Any exception is caught by WorldSession.HandleZonePacket and the packet dropped; what must not happen is
                // a hang or an allocation driven by a forged count.
                Assert.True(run.Result.Allocated < 16 << 20, $"{type.Name}: Read allocated {run.Result.Allocated:N0} bytes "
                    + $"from {input.Length} input bytes ({Wire.Show(input)})");
                Assert.False(run.Result.Error is OutOfMemoryException, $"{type.Name}: out of memory on {Wire.Show(input)}");
            }
        }
    }
}

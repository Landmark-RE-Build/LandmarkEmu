namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The zone opcode codec (ZoneOpcodeCodec.GetOpcodeBytes / GetOpcode) and the [ZoneMessage] table: docs/protocol.md §1.3
    /// and §1.6 — bases are u16 on the wire, PlayerUpdate 0x26 carries a u32 sub (26 00 ss 00 00 00) both ways.
    /// </summary>
    public class OpcodeCodecTests
    {
        /// <summary>The models on the legacy opcode form; a new-form model's header comes from the family table, which
        /// Packets/ZoneRegistryTests checks against this codec.</summary>
        private static IEnumerable<(Type Type, ZoneMessageAttribute Attribute)> Messages()
            => typeof(ZoneMessageOpcode).Assembly.GetTypes()
                .Select(t => (t, t.GetCustomAttribute<ZoneMessageAttribute>()))
                .Where(p => p.Item2 != null && p.Item2.IsLegacy())
                .OrderBy(p => p.t.FullName, StringComparer.Ordinal);

        public static IEnumerable<object[]> ClientMessages
            => Messages().Where(m => typeof(IReadable).IsAssignableFrom(m.Type)).Select(m => new object[] { m.Type.Name, m.Attribute.Opcode });

        public static IEnumerable<object[]> ServerMessages
            => Messages().Where(m => typeof(IWritable).IsAssignableFrom(m.Type)).Select(m => new object[] { m.Type.Name, m.Attribute.Opcode });

        public static IEnumerable<object[]> PlayerUpdateValues
            => Enum.GetValues<ZoneMessageOpcode>().Distinct().Where(IsPlayerUpdate).Select(o => new object[] { o });

        private static bool IsPlayerUpdate(ZoneMessageOpcode o) => (uint)o is >= 0x260000 and <= 0x2600FF or >= 0x26000000 and <= 0x2600FFFF;

        [Fact]
        public void PlayerUpdate_IsWrittenWithAU32Sub()
        {
            Assert.Equal(Wire.Hex("26 00 58 00 00 00"), ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.PlayerUpdateAddLightweightPcWire));
            Assert.Equal(Wire.Hex("26 00 01 00 00 00"), ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.PlayerUpdateRemovePlayerWire));
        }

        [Theory]
        [MemberData(nameof(PlayerUpdateValues))]
        public void PlayerUpdate_EveryValue_IsSixBytes_AndReadsBack(ZoneMessageOpcode opcode)
        {
            byte[] bytes = ZoneOpcodeCodec.GetOpcodeBytes(opcode);
            Assert.Equal(6, bytes.Length, $"{opcode} (0x{(uint)opcode:X}) → {Wire.Show(bytes)}");
            Assert.Equal(new byte[] { 0x26, 0x00 }, bytes[..2]);
            Assert.Equal(new byte[] { 0, 0, 0 }, bytes[3..]);
            (ZoneMessageOpcode? read, int length) = ZoneOpcodeCodec.GetOpcode(bytes.Concat(new byte[] { 0xAB, 0xCD }).ToArray());
            Assert.Equal(6, length);
            Assert.NotNull(read);
            // The two enum forms of one sub (0x2600ss "Wire" and 0x2600ss00) must name the same sub.
            uint sub = (uint)opcode <= 0x2600FF ? (uint)opcode & 0xFF : ((uint)opcode >> 8) & 0xFF;
            uint readSub = (uint)read.Value <= 0x2600FF ? (uint)read.Value & 0xFF : ((uint)read.Value >> 8) & 0xFF;
            Assert.Equal(sub, readSub);
        }

        /// <summary>The sub an enum value of PlayerUpdate names: 0x2600ss ("…Wire") or 0x2600ss00.</summary>
        private static uint PlayerUpdateSub(ZoneMessageOpcode opcode)
            => (uint)opcode <= 0x2600FF ? (uint)opcode & 0xFF : ((uint)opcode >> 8) & 0xFF;

        /// <summary>
        /// Every PlayerUpdate value gives the family table's header both ways (rewrite step W3.4): the codec writes the
        /// u32-sub header of ZoneFamilies' PlayerUpdate entry for it; that header, read by the codec, names the same sub
        /// with the header's length; the family entry reads the sub back from it; and the registry places the value at
        /// (PlayerUpdate, sub) with all four sub bytes.
        /// </summary>
        [Theory]
        [MemberData(nameof(PlayerUpdateValues))]
        public void PlayerUpdate_EveryValue_IsTheFamilyHeader_BothWays(ZoneMessageOpcode opcode)
        {
            ZoneFamily family = ZoneFamilies.All[ZoneBase.PlayerUpdate];
            uint sub = PlayerUpdateSub(opcode);
            byte[] header = family.Header(sub);
            Assert.Equal(header, ZoneOpcodeCodec.GetOpcodeBytes(opcode), $"{opcode} (0x{(uint)opcode:X})");

            byte[] packet = header.Concat(new byte[] { 0x01, 0x00, 0xAB }).ToArray();
            (ZoneMessageOpcode? read, int length) = ZoneOpcodeCodec.GetOpcode(packet);
            Assert.True(read != null && PlayerUpdateSub(read.Value) == sub && length == family.HeaderLength,
                $"{opcode}: {Wire.Show(packet)} reads as {read?.ToString() ?? "nothing"} (length {length})");
            Assert.Equal(header, ZoneOpcodeCodec.GetOpcodeBytes(read.Value), $"{opcode}: the value read back writes the same header");
            Assert.True(family.TryReadHeader(packet, out uint familySub, out _) && familySub == sub,
                $"{opcode}: the family entry reads sub 0x{familySub:X} from {Wire.Show(packet)}");
            Assert.Equal((ZoneBase.PlayerUpdate, sub, family.SubBytes), ZoneMessageRegistry.Default.LegacyPlace(opcode)!.Value, $"{opcode}");
        }

        /// <summary>
        /// The theories above run over every PlayerUpdate value of the enum: each value whose codec header starts with the
        /// family's base and carries a sub is in <see cref="PlayerUpdateValues"/>, and there are 165 of them (128 subs,
        /// 37 of them under both enum forms).
        /// </summary>
        [Fact]
        public void PlayerUpdateValues_AreEveryValueOfTheFamily()
        {
            var listed = PlayerUpdateValues.Select(r => (ZoneMessageOpcode)r[0]).ToHashSet();
            var missing = Enum.GetValues<ZoneMessageOpcode>().Distinct()
                .Where(o => ZoneMessageRegistry.Default.LegacyPlace(o) is (ZoneBase.PlayerUpdate, _, > 0))
                .Where(o => !listed.Contains(o)).Select(o => $"{o} (0x{(uint)o:X})");
            Assert.Empty(missing, "PlayerUpdate values the theories leave out");
            Assert.Equal(165, listed.Count, "PlayerUpdate enum values");
            Assert.Equal(128, listed.Select(PlayerUpdateSub).Distinct().Count(), "PlayerUpdate subs the enum names");
        }

        /// <summary>
        /// A PlayerUpdate header the enum cannot name reads as nothing (the new-form dispatcher and the unknown-opcode path
        /// see it): shorter than the u16 base and the u32 sub, or a sub above one byte (no packet the client builds).
        /// </summary>
        [Fact]
        public void PlayerUpdate_AHeaderTheEnumCannotName_ReadsAsNothing()
        {
            foreach (string hex in new[] { "26 00", "26 00 58", "26 00 58 00 00", "26 00 58 00 00 01", "26 00 58 01 00 00 AA",
                "26 00 00 00 00 80" })
            {
                (ZoneMessageOpcode? read, int length) = ZoneOpcodeCodec.GetOpcode(Wire.Hex(hex));
                Assert.True(read == null && length == 0, $"{hex} reads as {read?.ToString() ?? "nothing"} (length {length})");
            }
            // A sub the enum does not name (0x81: the highest value is 0x80 SetPlayerBio) reads as nothing too.
            Assert.False(Enum.IsDefined(typeof(ZoneMessageOpcode), 0x260081u) || Enum.IsDefined(typeof(ZoneMessageOpcode), 0x26008100u));
            Assert.Equal(((ZoneMessageOpcode?)null, 0), ZoneOpcodeCodec.GetOpcode(Wire.Hex("26 00 81 00 00 00 01")));
        }

        [Fact]
        public void Bases_AreTwoBytes()
        {
            Assert.Equal(Wire.Hex("13 00"), ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.ChatBase));
            Assert.Equal(Wire.Hex("0D 01"), ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.InstancedGameBase));
            Assert.Equal(Wire.Hex("01 00"), ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.Notifications));
            Assert.Equal(Wire.Hex("03 00"), ZoneOpcodeCodec.GetOpcodeBytes(ZoneMessageOpcode.PreferencePacket));
        }

        /// <summary>
        /// Every enum value is at least the u16 base on the wire: DebugDrawBase 0x0001 is wire bytes 00 01 (the enum's
        /// own comment), so dropping its leading zero byte sent a 1-byte opcode the client cannot read.
        /// </summary>
        [Fact]
        public void EveryOpcode_IsAtLeastTwoBytes()
        {
            var shortOnes = Enum.GetValues<ZoneMessageOpcode>().Distinct()
                .Select(o => (o, b: ZoneOpcodeCodec.GetOpcodeBytes(o))).Where(p => p.b.Length < 2)
                .Select(p => $"{p.o} (0x{(uint)p.o:X}) → {Wire.Show(p.b)}");
            Assert.Empty(shortOnes);
        }

        /// <summary>
        /// A client packet must decode to the opcode its model is registered under, or it reaches no factory and is
        /// dropped as "unreadable". The header length must be what GetOpcodeBytes wrote.
        /// </summary>
        [Theory]
        [MemberData(nameof(ClientMessages))]
        public void ClientMessage_OpcodeDecodesToItsModel(string model, ZoneMessageOpcode opcode)
        {
            byte[] header = ZoneOpcodeCodec.GetOpcodeBytes(opcode);
            byte[] packet = header.Concat(new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 }).ToArray();
            (ZoneMessageOpcode? read, int length) = ZoneOpcodeCodec.GetOpcode(packet);
            Assert.True(read == opcode, $"{model}: {opcode} (0x{(uint)opcode:X}, bytes {Wire.Show(header)}) decodes as "
                + $"{(read?.ToString() ?? "nothing")}{(read != null ? $" (0x{(uint)read:X})" : "")}");
            Assert.Equal(header.Length, length);
        }

        /// <summary>The same check with a body starting with a non-zero byte (a sub-opcode).</summary>
        [Theory]
        [MemberData(nameof(ClientMessages))]
        public void ClientMessage_OpcodeDecodes_WithAnyBody(string model, ZoneMessageOpcode opcode)
        {
            byte[] header = ZoneOpcodeCodec.GetOpcodeBytes(opcode);
            foreach (byte first in new byte[] { 0x01, 0x02, 0x05, 0x10, 0x26, 0x80, 0xFF })
            {
                byte[] packet = header.Concat(new byte[] { first, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 }).ToArray();
                (ZoneMessageOpcode? read, int length) = ZoneOpcodeCodec.GetOpcode(packet);
                Assert.True(read == opcode && length == header.Length, $"{model}: {opcode} (bytes {Wire.Show(header)}) + body "
                    + $"{first:X2} 01 … decodes as {(read?.ToString() ?? "nothing")} (length {length})");
            }
        }

        /// <summary>
        /// Every legacy server model has a wire form, and none is left: since rewrite steps W3.2 and W3.8 (KeepAlive, the
        /// last one) every model the server writes is in the new form, so the theory that ran over them ran out of rows and
        /// is this fact (as <see cref="NoZoneHandler_IsLegacy"/> for the handlers). A new server model uses the new form.
        /// </summary>
        [Fact]
        public void NoServerMessage_IsLegacy()
        {
            List<object[]> legacy = ServerMessages.ToList();
            foreach (object[] row in legacy)
            {
                byte[] header = ZoneOpcodeCodec.GetOpcodeBytes((ZoneMessageOpcode)row[1]);
                Assert.InRange(header.Length, 2, 6, $"{row[0]}: {row[1]} → {Wire.Show(header)}");
            }
            Assert.True(legacy.Count == 0, "legacy server models: " + string.Join(", ", legacy.Select(r => r[0])));
        }

        /// <summary>
        /// The message table builds (a duplicate client opcode or handler throws at server start), and it sends every
        /// legacy server model under its own opcode. Found from the attributes (Phase 4 core step 3: until then one model,
        /// KeepAlive, was named here, so its family could not move to the new form without editing this test).
        /// </summary>
        [Fact]
        public void MessageManager_Initialises()
        {
            FakeWorld.EnsureMessageTable();
            var wrong = new List<string>();
            int count = 0;
            foreach ((Type type, ZoneMessageAttribute attribute) in Messages().Where(m => typeof(IWritable).IsAssignableFrom(m.Type)
                && !m.Type.IsAbstract && m.Type.GetConstructor(Type.EmptyTypes) != null))
            {
                count++;
                var model = (IWritable)Activator.CreateInstance(type);
                if (!ZoneMessageManager.Instance.GetOpcode(model, out ZoneMessageOpcode op) || op != attribute.Opcode)
                    wrong.Add($"{type.Name}: {attribute.Opcode}");
            }
            // No legacy server model is left since rewrite step W3.8 (NoServerMessage_IsLegacy); the legacy readers remain.
            Assert.True(count > 0 || !ServerMessages.Any(), "no legacy server model checked");
            Assert.Empty(wrong);
        }

        // ---- the new-form models without a sub (Phase 4 core step 3) ---------------------------------------------------

        /// <summary>
        /// The new-form models of a family without a sub (<c>[ZoneMessage(ZoneBase.X, Direction)]</c>), from the protocol
        /// registry. A legacy no-sub model had its cases above (two per client model, one per server model, one per
        /// handler); when its family moves, these take their place, so moving a family never lowers the test count.
        /// </summary>
        private static IEnumerable<(Type Type, ZoneMessageKey Key, Direction Direction)> NewFormNoSub()
            => ZoneMessageRegistry.Default.Keys.Where(k => k.Value.Sub == null)
                .Select(k => (k.Key, k.Value, k.Key.GetCustomAttribute<ZoneMessageAttribute>()!.Direction))
                .OrderBy(m => m.Item1.FullName, StringComparer.Ordinal);

        public static IEnumerable<object[]> NewFormNoSubClientMessages
            => NewFormNoSub().Where(m => m.Direction != Direction.ToClient).Select(m => new object[] { m.Type.Name, m.Key.Family });

        public static IEnumerable<object[]> NewFormNoSubServerMessages
            => NewFormNoSub().Where(m => m.Direction != Direction.ToServer).Select(m => new object[] { m.Type.Name, m.Key.Family });

        public static IEnumerable<object[]> NewFormNoSubHandlers
            => typeof(WorldSession).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .Select(m => (Method: m, Attribute: m.GetCustomAttribute<ZoneMessageHandlerAttribute>()))
                .Where(x => x.Attribute != null && !x.Attribute.IsLegacy())
                .Select(x => (x.Method, Model: x.Method.GetParameters().LastOrDefault()?.ParameterType))
                .Where(x => x.Model != null && ZoneMessageRegistry.Default.Keys.TryGetValue(x.Model, out ZoneMessageKey k) && k.Sub == null)
                .OrderBy(x => x.Method.DeclaringType!.Name + "." + x.Method.Name, StringComparer.Ordinal)
                .Select(x => new object[] { $"{x.Method.DeclaringType!.Name}.{x.Method.Name}", x.Method });

        /// <summary>A no-sub client model's header is the family's u16 base, the legacy codec reads it as the family's
        /// base opcode, and the registry finds the model there (the place the dispatcher looks).</summary>
        [Theory]
        [MemberData(nameof(NewFormNoSubClientMessages))]
        public void NewFormClientMessage_HeaderDecodesToItsModel(string model, ZoneBase family)
        {
            byte[] header = ZoneFamilies.All[family].Header(0);
            Assert.Equal(new[] { (byte)((ushort)family & 0xFF), (byte)((ushort)family >> 8) }, header, $"{model}: {Wire.Show(header)}");
            byte[] packet = header.Concat(new byte[8]).ToArray();
            (ZoneMessageOpcode? read, int length) = ZoneOpcodeCodec.GetOpcode(packet);
            Assert.True(read != null && ZoneOpcodeCodec.GetOpcodeBytes(read.Value).SequenceEqual(header) && length == header.Length,
                $"{model}: {Wire.Show(header)} decodes as {read?.ToString() ?? "nothing"} (length {length})");
            Assert.True(ZoneMessageRegistry.Default.TryGetModel(new ZoneMessageKey(family, null, Direction.ToServer), out Type type)
                && type.Name == model, $"{model}: the registry has {type?.Name ?? "nothing"} at {family}");
        }

        /// <summary>The same with a body starting with a non-zero byte: a family without a sub reads no sub from the body.</summary>
        [Theory]
        [MemberData(nameof(NewFormNoSubClientMessages))]
        public void NewFormClientMessage_HeaderDecodes_WithAnyBody(string model, ZoneBase family)
        {
            ZoneFamily entry = ZoneFamilies.All[family];
            foreach (byte first in new byte[] { 0x01, 0x02, 0x05, 0x10, 0x26, 0x80, 0xFF })
            {
                byte[] packet = entry.Header(0).Concat(new byte[] { first, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 }).ToArray();
                Assert.True(entry.TryReadHeader(packet, out uint sub, out _) && sub == 0 && entry.HeaderLength == 2,
                    $"{model}: {Wire.Show(packet)} reads sub {sub} with a {entry.HeaderLength}-byte header");
            }
        }

        /// <summary>A no-sub server model's packet is its family's u16 base, the legacy codec's bytes of that base.</summary>
        [Theory]
        [MemberData(nameof(NewFormNoSubServerMessages))]
        public void NewFormServerMessage_HasAWireForm(string model, ZoneBase family)
        {
            byte[] header = ZoneFamilies.All[family].Header(0);
            Assert.InRange(header.Length, 2, 6, $"{model}: {family} → {Wire.Show(header)}");
            Assert.Equal(ZoneOpcodeCodec.GetOpcodeBytes((ZoneMessageOpcode)(uint)(((ushort)family & 0xFF) << 8 | (ushort)family >> 8)),
                header, $"{model}: the family header is the legacy codec's bytes of the base");
        }

        /// <summary>A new-form handler of a no-sub model is what the dispatcher binds: public static void
        /// (WorldSession, model), the model a client packet (ToServer or Both).</summary>
        [Theory]
        [MemberData(nameof(NewFormNoSubHandlers))]
        public void NewFormHandler_TakesAClientModel(string handler, MethodInfo method)
        {
            Assert.True(method.IsPublic && method.IsStatic && method.ReturnType == typeof(void), $"{handler}: not public static void");
            ParameterInfo[] parameters = method.GetParameters();
            Assert.True(parameters.Length == 2 && parameters[0].ParameterType.IsAssignableFrom(typeof(WorldSession)),
                $"{handler}: a handler takes (WorldSession, model)");
            Direction direction = parameters[1].ParameterType.GetCustomAttribute<ZoneMessageAttribute>()!.Direction;
            Assert.True(direction != Direction.ToClient, $"{handler}: its model {parameters[1].ParameterType.Name} is server-to-client");
        }

        // ---- the new-form models with a sub (rewrite step W3.4) ----------------------------------------------------------

        /// <summary>
        /// The new-form models of a family with a sub (<c>[ZoneMessage(ZoneBase.X, XSub.Y, Direction)]</c>), from the
        /// protocol registry: the same cases as the no-sub ones above (two per client model, one per server model, one per
        /// handler), so moving a legacy sub model to the new form no longer lowers the test count either.
        /// </summary>
        private static IEnumerable<(Type Type, ZoneMessageKey Key, Direction Direction)> NewFormSub()
            => ZoneMessageRegistry.Default.Keys.Where(k => k.Value.Sub != null)
                .Select(k => (k.Key, k.Value, k.Key.GetCustomAttribute<ZoneMessageAttribute>()!.Direction))
                .OrderBy(m => m.Item1.FullName, StringComparer.Ordinal);

        public static IEnumerable<object[]> NewFormSubClientMessages
            => NewFormSub().Where(m => m.Direction != Direction.ToClient).Select(m => new object[] { m.Type.Name, m.Key.Family, m.Key.Sub!.Value });

        public static IEnumerable<object[]> NewFormSubServerMessages
            => NewFormSub().Where(m => m.Direction != Direction.ToServer).Select(m => new object[] { m.Type.Name, m.Key.Family, m.Key.Sub!.Value });

        public static IEnumerable<object[]> NewFormSubHandlers
            => typeof(WorldSession).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .Select(m => (Method: m, Attribute: m.GetCustomAttribute<ZoneMessageHandlerAttribute>()))
                .Where(x => x.Attribute != null && !x.Attribute.IsLegacy())
                .Select(x => (x.Method, Model: x.Method.GetParameters().LastOrDefault()?.ParameterType))
                .Where(x => x.Model != null && ZoneMessageRegistry.Default.Keys.TryGetValue(x.Model, out ZoneMessageKey k) && k.Sub != null)
                .OrderBy(x => x.Method.DeclaringType!.Name + "." + x.Method.Name, StringComparer.Ordinal)
                .Select(x => new object[] { $"{x.Method.DeclaringType!.Name}.{x.Method.Name}", x.Method });

        /// <summary>
        /// A sub client model's header is its family's u16 base, the extras and the sub at the family's width; the family
        /// entry reads that sub back from it with the header's length, and the registry finds the model there (the place
        /// the dispatcher looks). What the legacy codec reads from the packet, if anything, it writes back as the same
        /// leading bytes (a PlayerUpdate value as the whole header).
        /// </summary>
        [Theory]
        [MemberData(nameof(NewFormSubClientMessages))]
        public void NewFormSubClientMessage_HeaderDecodesToItsModel(string model, ZoneBase family, uint sub)
        {
            ZoneFamily entry = ZoneFamilies.All[family];
            byte[] header = entry.Header(sub);
            Assert.Equal(new[] { (byte)((ushort)family & 0xFF), (byte)((ushort)family >> 8) }, header[..2], $"{model}: {Wire.Show(header)}");
            byte[] packet = header.Concat(new byte[8]).ToArray();
            Assert.True(entry.TryReadHeader(packet, out uint read, out _) && read == sub && header.Length == entry.HeaderLength,
                $"{model}: {Wire.Show(packet)} reads sub 0x{read:X} with a {entry.HeaderLength}-byte header");
            (ZoneMessageOpcode? opcode, int length) = ZoneOpcodeCodec.GetOpcode(packet);
            Assert.True(opcode == null || ZoneOpcodeCodec.GetOpcodeBytes(opcode.Value).SequenceEqual(packet[..length]),
                $"{model}: the codec reads {Wire.Show(packet)} as {opcode} (length {length}), which it writes otherwise");
            Assert.True(ZoneMessageRegistry.Default.TryGetModel(new ZoneMessageKey(family, sub, Direction.ToServer), out Type type)
                && type.Name == model, $"{model}: the registry has {type?.Name ?? "nothing"} at {family} sub 0x{sub:X}");
        }

        /// <summary>The same with a body starting with a non-zero byte: the sub is read from the header only.</summary>
        [Theory]
        [MemberData(nameof(NewFormSubClientMessages))]
        public void NewFormSubClientMessage_HeaderDecodes_WithAnyBody(string model, ZoneBase family, uint sub)
        {
            ZoneFamily entry = ZoneFamilies.All[family];
            foreach (byte first in new byte[] { 0x01, 0x02, 0x05, 0x10, 0x26, 0x80, 0xFF })
            {
                byte[] packet = entry.Header(sub).Concat(new byte[] { first, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 }).ToArray();
                Assert.True(entry.TryReadHeader(packet, out uint read, out _) && read == sub,
                    $"{model}: {Wire.Show(packet)} reads sub 0x{read:X} with a {entry.HeaderLength}-byte header");
            }
        }

        /// <summary>
        /// A sub server model's packet starts with its family's header (u16 base, extras, the sub at the family's width),
        /// and every legacy enum value standing for the same place with the whole sub is written by the codec as that
        /// header (both ways: a PlayerUpdate value and its server model give the same six bytes).
        /// </summary>
        [Theory]
        [MemberData(nameof(NewFormSubServerMessages))]
        public void NewFormSubServerMessage_HasAWireForm(string model, ZoneBase family, uint sub)
        {
            ZoneFamily entry = ZoneFamilies.All[family];
            byte[] header = entry.Header(sub);
            Assert.InRange(header.Length, 3, 7, $"{model}: {family} sub 0x{sub:X} → {Wire.Show(header)}");
            foreach (ZoneMessageOpcode opcode in LegacyValuesAt(family, sub, entry.SubBytes))
                Assert.Equal(header, ZoneOpcodeCodec.GetOpcodeBytes(opcode), $"{model}: the legacy codec's bytes of {opcode}");
        }

        /// <summary>The enum values the registry places at (family, sub) holding all of the family's sub bytes.</summary>
        private static IEnumerable<ZoneMessageOpcode> LegacyValuesAt(ZoneBase family, uint sub, int subBytes)
            => Enum.GetValues<ZoneMessageOpcode>().Distinct()
                .Where(o => ZoneMessageRegistry.Default.LegacyPlace(o) is { } place && place == (family, sub, subBytes));

        /// <summary>A new-form handler of a sub model is what the dispatcher binds: public static void (WorldSession,
        /// model), the model a client packet (ToServer or Both).</summary>
        [Theory]
        [MemberData(nameof(NewFormSubHandlers))]
        public void NewFormSubHandler_TakesAClientModel(string handler, MethodInfo method)
            => NewFormHandler_TakesAClientModel(handler, method);

        [Fact]
        public void ClientMessageOpcodes_AreUnique()
        {
            var dupes = Messages().Where(m => typeof(IReadable).IsAssignableFrom(m.Type))
                .GroupBy(m => m.Attribute.Opcode).Where(g => g.Count() > 1)
                .Select(g => $"{g.Key}: {string.Join(", ", g.Select(m => m.Type.Name))}");
            Assert.Empty(dupes);
        }

        /// <summary>
        /// Two enum names on one value make Enum.IsDefined / ToString ambiguous (logs, OpcodeStats) — allowed only where
        /// listed.
        /// </summary>
        [Fact]
        public void EnumValues_HaveOneName()
        {
            var dupes = Enum.GetNames<ZoneMessageOpcode>()
                .GroupBy(n => (uint)Enum.Parse<ZoneMessageOpcode>(n)).Where(g => g.Count() > 1)
                .Select(g => $"0x{g.Key:X}: {string.Join(", ", g)}");
            Assert.Empty(dupes);
        }

        /// <summary>
        /// A value carrying a sub-opcode is the base's wire bytes then the sub: 3 bytes XX 00 ss / XX 01 ss (u8 sub; 01 = a
        /// two-byte base 0x1XX) or 4 bytes XX 00 ss ss / XX 01 ss ss. Anything else is a typo (0x2900F00 was a digit short).
        /// </summary>
        [Fact]
        public void SubCarryingValues_HaveTheBaseForm()
        {
            var bad = Enum.GetValues<ZoneMessageOpcode>().Distinct().Where(o => (uint)o > 0xFFFF)
                .Where(o => ((uint)o > 0xFFFFFF ? ((uint)o >> 16) & 0xFF : ((uint)o >> 8) & 0xFF) > 1)
                .Select(o => $"{o} = 0x{(uint)o:X}");
            Assert.Empty(bad);
        }

        /// <summary>
        /// Every (base, sub) the enum carries is a packet of the 0.695 client, named alike: checked against the client's
        /// packet-id tables. Data/packet_ids_695.tsv is a copy of the research workspace's re/out/packet_ids_695.tsv
        /// (base, sub, base name, packet class name: structure only, no game content), copied next to the test binary.
        /// </summary>
        [Fact]
        public void SubCarryingValues_MatchThe695IdTable()
        {
            string table = System.IO.Path.Combine(AppContext.BaseDirectory, "Data", "packet_ids_695.tsv");
            var ids = new Dictionary<(uint, uint), string>();
            foreach (string line in System.IO.File.ReadLines(table).Skip(1))
            {
                string[] f = line.Split('	');
                if (f.Length >= 4)
                    ids[(Convert.ToUInt32(f[0], 16), Convert.ToUInt32(f[1], 16))] = f[3];
            }
            // Subs the client builds in its dispatcher without a PacketId constant: PlayerUpdate 0x65
            // RequestAnimationSelection (0.695 FUN_142cdfa60 case 100 sets the class's sub to 0x65 itself).
            ids[(0x26, 0x65)] = "PlayerUpdatePacketRequestAnimationSelection";
            // Families the id tables do not list (no PacketId constants in the client): checked by their own tests.
            var unlisted = new HashSet<uint> { 0x9A, 0x2F };
            var problems = new List<string>();
            foreach (string name in Enum.GetNames<ZoneMessageOpcode>())
            {
                uint v = (uint)Enum.Parse<ZoneMessageOpcode>(name);
                if (v <= 0xFFFF)
                    continue;
                (uint baseId, uint sub) = v > 0xFFFFFF
                    ? ((v >> 24) | ((v >> 16) & 0xFF) << 8, ((v >> 8) & 0xFF) | (v & 0xFF) << 8)
                    : ((v >> 16) | ((v >> 8) & 0xFF) << 8, v & 0xFF);
                if (unlisted.Contains(baseId))
                    continue;
                if (!ids.TryGetValue((baseId, sub), out string packet))
                {
                    problems.Add($"{name} = 0x{v:X}: base 0x{baseId:X} sub 0x{sub:X} is not in the 0.695 id table");
                    continue;
                }
                string key = Normalise(packet);
                string ours = name.Replace("Wire", "").ToLowerInvariant();
                // Client spellings the enum corrects or shortens.
                ours = ours.Replace("dynamicinteraction", "dyanmicinteraction").Replace("playerupdatecombat", "playercombat");
                if (!ours.Contains(key))
                    problems.Add($"{name} = 0x{v:X}: the client calls base 0x{baseId:X} sub 0x{sub:X} {packet}");
            }
            Assert.Empty(problems);
        }

        private static string Normalise(string packet)
        {
            packet = packet.Split("::").Last();
            foreach (string pattern in new[] { @".*PacketId_?", @".*Packet", @"^cPlayerUpdate", @"^cPlayer", @"^c" })
            {
                string n = System.Text.RegularExpressions.Regex.Replace(packet, pattern, "");
                if (n != packet)
                    return n.Replace("_", "").ToLowerInvariant();
            }
            return packet.ToLowerInvariant();
        }

        public static IEnumerable<object[]> Handlers
            => typeof(WorldSession).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .Select(m => (m, a: m.GetCustomAttribute<ZoneMessageHandlerAttribute>()))
                .Where(x => x.a != null && x.a.IsLegacy())   // new-form handlers: Packets/ZoneDispatcherTests, MessageManagerRegistrationTests
                .OrderBy(x => x.m.DeclaringType!.Name + "." + x.m.Name, StringComparer.Ordinal)
                .Select(x => new object[] { $"{x.m.DeclaringType!.Name}.{x.m.Name}", x.a.Opcode, x.m });

        /// <summary>
        /// No zone handler is legacy any more (rewrite step W3.8 moved the last three, KeepAlive, ClientLogout and
        /// CharacterSelectSessionRequest, onto their new-form models; this was a theory over the legacy handlers): a zone
        /// handler is a bare <c>[ZoneMessageHandler]</c> on a new-form model (Packets/ZoneDispatcherTests,
        /// MessageManagerRegistrationTests check those). Since step W3.5 the legacy form has no constructor
        /// (<see cref="TheHandlerAttribute_HasOnlyTheBareForm"/>); should it come back, a legacy handler must still pass
        /// <see cref="CheckLegacyHandler"/>, which ran per handler before.
        /// </summary>
        [Fact]
        public void NoZoneHandler_IsLegacy()
        {
            List<object[]> legacy = Handlers.ToList();
            foreach (object[] row in legacy)
                CheckLegacyHandler((string)row[0], (ZoneMessageOpcode)row[1], (MethodInfo)row[2]);
            Assert.True(legacy.Count == 0, "legacy zone handlers: " + string.Join(", ", legacy.Select(r => r[0])));
        }

        /// <summary>
        /// The legacy handler form, <c>[ZoneMessageHandler(ZoneMessageOpcode.X)]</c>, lost its constructor in step W3.5
        /// (no handler used it after W3.8): the attribute has the bare form only, so a new handler is bound by its model's
        /// type and cannot go back onto the opcode table.
        /// </summary>
        [Fact]
        public void TheHandlerAttribute_HasOnlyTheBareForm()
        {
            ConstructorInfo[] constructors = typeof(ZoneMessageHandlerAttribute).GetConstructors(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.Single(constructors);
            Assert.Empty(constructors[0].GetParameters());
        }

        /// <summary>
        /// A legacy handler runs only for a packet its opcode's model read (WorldSession.HandleZonePacket: no model →
        /// "unreadable", the handler never runs), and the model is cast to the handler's parameter type (a mismatch throws
        /// on every packet). The registration only takes public methods (ZoneMessageManager uses GetMethods()).
        /// </summary>
        private static void CheckLegacyHandler(string handler, ZoneMessageOpcode opcode, MethodInfo method)
        {
            Assert.True(method.IsPublic, $"{handler} is not public: ZoneMessageManager never registers it");
            Type model = Messages().Where(m => typeof(IReadable).IsAssignableFrom(m.Type) && m.Attribute.Opcode == opcode)
                .Select(m => m.Type).SingleOrDefault();
            Assert.True(model != null, $"{handler}: no IReadable [ZoneMessage({opcode})] model, so the packet is dropped before it");
            ParameterInfo[] parameters = method.GetParameters();
            Type parameter = parameters[^1].ParameterType;
            Assert.True(parameter.IsAssignableFrom(model), $"{handler} takes {parameter.Name}, the model is {model.Name}");
            if (method.IsStatic)
                Assert.True(parameters.Length == 2 && parameters[0].ParameterType.IsAssignableFrom(typeof(WorldSession)),
                    $"{handler}: a static handler takes (WorldSession, message)");
            else
                Assert.True(parameters.Length == 1 && method.DeclaringType!.IsAssignableFrom(typeof(WorldSession)),
                    $"{handler}: an instance handler must be a WorldSession method taking (message)");
        }

        [Fact]
        public void HandlerOpcodes_AreUnique()
        {
            var dupes = Handlers.GroupBy(h => (ZoneMessageOpcode)h[1]).Where(g => g.Count() > 1)
                .Select(g => $"{g.Key}: {string.Join(", ", g.Select(h => h[0]))}");
            Assert.Empty(dupes);
        }
    }
}

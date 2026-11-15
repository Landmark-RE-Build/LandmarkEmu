namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The packet model helpers of LandmarkEmulator.Protocol (rewrite step W0.5, docs/refactor-plan.md "Packet models"),
    /// against hand-built bytes (<see cref="Layout"/>): the explicit-width reads and writes, the lists and their count
    /// check, records, the lenient reads and the tail; ZoneMessage, RawZoneMessage, ZonePacket.Of, ZoneWire.Encode, the
    /// dispatcher's Source, session.Send and SendToAll (serialize once).
    /// </summary>
    public sealed class PacketIOTests
    {
        [Fact]
        public void ExplicitWidths_WriteWhatLayoutBuilds()
        {
            byte[] written = Wire.Write(w =>
            {
                w.WriteU8(0x12);
                w.WriteU16(0x3456);
                w.WriteU32(0x789ABCDE);
                w.WriteU64(0x0102030405060708);
                w.WriteI32(-2);
                w.WriteI64(-3);
                w.WriteF32(1.5f);
                w.WriteF64(-2.25);
                w.WriteBool(true);
                w.WriteStr("hé");
            });
            byte[] expected = new Layout().U8(0x12).U16(0x3456).U32(0x789ABCDE).U64(0x0102030405060708).I32(-2)
                .Raw(BitConverter.GetBytes(-3L)).F32(1.5f).F64(-2.25).Bool(true).Str("hé").ToArray();
            Assert.Equal(expected, written);
        }

        [Fact]
        public void ExplicitWidths_ReadWhatTheyWrite()
        {
            var r = new GamePacketReader(new Layout().U8(0x12).U16(0x3456).U32(0x789ABCDE).U64(0x0102030405060708).I32(-2)
                .Raw(BitConverter.GetBytes(-3L)).F32(1.5f).F64(-2.25).Bool(true).Str("hé").ToArray());
            Assert.Equal((byte)0x12, r.ReadU8());
            Assert.Equal((ushort)0x3456, r.ReadU16());
            Assert.Equal(0x789ABCDEu, r.ReadU32());
            Assert.Equal(0x0102030405060708ul, r.ReadU64());
            Assert.Equal(-2, r.ReadI32());
            Assert.Equal(-3L, r.ReadI64());
            Assert.Equal(1.5f, r.ReadF32());
            Assert.Equal(-2.25, r.ReadF64());
            Assert.True(r.ReadBool());
            Assert.Equal("hé", r.ReadStr());
            Assert.Equal(0u, r.BytesRemaining);
        }

        [Fact]
        public void Lists_HaveTheirCountInFront()
        {
            var items = new List<uint> { 7, 8 };
            Assert.Equal(new Layout().U32(2).U32(7).U32(8).ToArray(), Wire.Write(w => w.WriteList(items, (x, v) => x.WriteU32(v))));
            Assert.Equal(new Layout().U16(2).U32(7).U32(8).ToArray(), Wire.Write(w => w.WriteList16(items, (x, v) => x.WriteU32(v))));
            Assert.Equal(new Layout().U8(2).U32(7).U32(8).ToArray(), Wire.Write(w => w.WriteList8(items, (x, v) => x.WriteU32(v))));
            Assert.Equal(items, new GamePacketReader(new Layout().U32(2).U32(7).U32(8).ToArray()).ReadList(r => r.ReadU32(), 4));
            Assert.Equal(items, new GamePacketReader(new Layout().U16(2).U32(7).U32(8).ToArray()).ReadList16(r => r.ReadU32(), 4));
            Assert.Equal(items, new GamePacketReader(new Layout().U8(2).U32(7).U32(8).ToArray()).ReadList8(r => r.ReadU32(), 4));
            Assert.Equal(items, new GamePacketReader(new Layout().U32(7).U32(8).ToArray()).ReadFixed(2, r => r.ReadU32()));
        }

        /// <summary>A forged count (4 billion, or more elements than bytes left) throws before anything is allocated.</summary>
        [Fact]
        public void AListCount_IsCheckedAgainstTheBytesLeft()
        {
            Assert.Throws<InvalidDataException>(() => new GamePacketReader(new Layout().U32(uint.MaxValue).U32(1).ToArray()).ReadList(r => r.ReadU32(), 4));
            Assert.Throws<InvalidDataException>(() => new GamePacketReader(new Layout().U32(3).U32(1).U32(2).ToArray()).ReadList(r => r.ReadU32(), 4));
            Assert.Throws<InvalidDataException>(() => new GamePacketReader(new Layout().U16(0xFFFF).ToArray()).ReadList16(r => r.ReadU8()));
        }

        private sealed class Pair : IZoneRecord
        {
            public uint A { get; set; }
            public byte B { get; set; }
            public void Read(GamePacketReader reader) { A = reader.ReadU32(); B = reader.ReadU8(); }
            public void Write(GamePacketWriter writer) { writer.WriteU32(A); writer.WriteU8(B); }
        }

        [Fact]
        public void Records_ReadAndWriteInPlace()
        {
            byte[] one = new Layout().U32(9).U8(1).ToArray();
            Assert.Equal(one, Wire.Write(w => w.WriteRecord(new Pair { A = 9, B = 1 })));
            Pair read = new GamePacketReader(one).ReadRecord<Pair>();
            Assert.Equal(9u, read.A);
            Assert.Equal((byte)1, read.B);
            byte[] list = new Layout().U32(2).U32(9).U8(1).U32(10).U8(2).ToArray();
            Assert.Equal(list, Wire.Write(w => w.WriteRecords(new[] { new Pair { A = 9, B = 1 }, new Pair { A = 10, B = 2 } })));
            Assert.Equal(new uint[] { 9, 10 }, new GamePacketReader(list).ReadRecords<Pair>(5).Select(p => p.A).ToArray());
        }

        [Fact]
        public void LenientReads_GiveTheFallback_WhenTheBodyRunsShort()
        {
            var r = new GamePacketReader(new Layout().U16(0x1234).U8(5).ToArray());
            Assert.False(r.TryReadU32(out uint u32, 77));
            Assert.Equal(77u, u32);
            Assert.Equal(3u, r.BytesRemaining, "a failed lenient read consumes nothing");
            Assert.True(r.TryReadU16(out ushort u16));
            Assert.Equal((ushort)0x1234, u16);
            Assert.True(r.TryReadU8(out byte u8));
            Assert.Equal((byte)5, u8);
            Assert.False(r.TryReadU8(out _));
            Assert.False(r.TryReadU64(out ulong u64, 3));
            Assert.Equal(3ul, u64);
            Assert.False(r.TryReadF32(out float f, 0.5f));
            Assert.Equal(0.5f, f);
            Assert.False(r.TryReadBool(out bool b, true));
            Assert.True(b);
        }

        [Fact]
        public void ReadToEnd_KeepsTheTail()
        {
            var r = new GamePacketReader(new Layout().U8(1).Raw("AA BB").ToArray());
            r.ReadU8();
            Assert.Equal(Wire.Hex("AA BB"), r.ReadToEnd());
            Assert.Empty(r.ReadToEnd());
        }

        // ---- ZoneMessage, packets and sending -------------------------------------------------------------------------

        private const ZoneBase TestFamily = (ZoneBase)0x7F01;

        private static readonly IReadOnlyDictionary<ZoneBase, ZoneFamily> Table
            = ZoneFamilies.Table(new ZoneFamily(TestFamily, SubWidth.U8, true, "Test U8"));

        /// <summary>A lenient new-form test model: u32 crc, 0 and Truncated when the body is short.</summary>
        [ZoneMessage(TestFamily, 3, Direction.Both)]
        public sealed class Crc : ZoneMessage
        {
            public uint Value { get; set; }

            public override void Read(GamePacketReader reader)
            {
                if (!reader.TryReadU32(out uint value))
                    Truncated = true;
                Value = value;
            }

            public override void Write(GamePacketWriter writer) => writer.WriteU32(Value);
        }

        private static ZoneMessageRegistry TestRegistry() => ZoneMessageRegistry.Build(new[] { typeof(Crc) }, Table);

        private const ZoneBase SequencedFamily = (ZoneBase)0x7F06;

        /// <summary>A model of a family with a sequence in its header (as Resources 0xC4): <see cref="IZoneSequenced"/>.</summary>
        [ZoneMessage(SequencedFamily, 2, Direction.Both)]
        public sealed class Stamped : ZoneMessage, IZoneSequenced
        {
            public uint Sequence { get; set; }
            public byte Value { get; set; }
            public override void Read(GamePacketReader reader) => Value = reader.ReadU8();
            public override void Write(GamePacketWriter writer) => writer.WriteU8(Value);
        }

        public static class StampedHandler
        {
            public static Stamped Last;
            [ZoneMessageHandler] public static void Seen(object session, Stamped message) => Last = message;
        }

        /// <summary>
        /// A sequenced model's packet carries its sequence between the base and the sub, and the dispatcher hands a read
        /// model the sequence of its header (core step 3: before, ZonePacket.Of always wrote 0, so a Resources 0xC4 model
        /// could not keep its sequence).
        /// </summary>
        [Fact]
        public void ASequencedModel_CarriesItsSequenceInTheHeader()
        {
            ZoneMessageRegistry registry = ZoneMessageRegistry.Build(new[] { typeof(Stamped) },
                ZoneFamilies.Table(new ZoneFamily(SequencedFamily, SubWidth.U8, true, "Test sequenced", HeaderExtra.Sequence)));
            ZonePacket packet = ZonePacket.Of(new Stamped { Sequence = 0x12345678, Value = 9 }, registry);
            Assert.Equal(Wire.Hex("06 7F 78 56 34 12 02"), packet.Header);
            Assert.Equal(Wire.Hex("09"), packet.Data);
            var dispatcher = new ZoneDispatcher<object>(registry, new[] { typeof(StampedHandler) });
            dispatcher.Decode(null, Wire.Hex("06 7F 21 43 65 87 02 05"), Direction.ToServer).Run(null);
            Assert.Equal(0x87654321u, StampedHandler.Last.Sequence);
            Assert.Equal((byte)5, StampedHandler.Last.Value);
        }

        [Fact]
        public void ALenientModel_SaysWhenItRanShort()
        {
            var full = new Crc();
            full.Read(new GamePacketReader(new Layout().U32(5).ToArray()));
            Assert.False(full.Truncated);
            Assert.Equal(5u, full.Value);
            var shortOne = new Crc();
            shortOne.Read(new GamePacketReader(new Layout().U16(5).ToArray()));
            Assert.True(shortOne.Truncated);
            Assert.Equal(0u, shortOne.Value);
        }

        [Fact]
        public void ANewFormPacket_CarriesTheFamilyHeader()
        {
            ZonePacket packet = ZonePacket.Of(new Crc { Value = 0x11223344 }, TestRegistry());
            Assert.Equal(Wire.Hex("01 7F 03"), packet.Header);
            Assert.Equal(new Layout().U32(0x11223344).ToArray(), packet.Data);
            Assert.Equal(Wire.Hex("01 7F 03 44 33 22 11"), LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(new Crc { Value = 0x11223344 }, TestRegistry()));
        }

        /// <summary>
        /// A legacy server model of the protocol project whose default instance writes and that has no size in front (the
        /// first by name), standing in for every legacy model in the tests below. Picked from the registry (Phase 4 core
        /// step 3: until then GameTimeSync was named, so its family could not move to the new form without editing this
        /// file); null once no legacy model is left (W3.5).
        /// </summary>
        private static IWritable ALegacyModel()
        {
            ZoneMessageRegistry registry = ZoneMessageRegistry.Default;
            foreach ((Type type, ZoneMessageOpcode opcode) in registry.LegacyOpcodes.OrderBy(p => p.Key.FullName, StringComparer.Ordinal))
            {
                if (!typeof(IWritable).IsAssignableFrom(type) || type.IsAbstract || type.GetConstructor(Type.EmptyTypes) == null
                    || (registry.LegacyFactories.TryGetValue(opcode, out ZoneMessageRegistry.LegacyEntry entry) && entry.PrependSize))
                    continue;
                var model = (IWritable)Activator.CreateInstance(type);
                try
                {
                    Wire.Write(model);
                    return model;
                }
                catch (Exception)
                {
                    // a default instance that cannot be written (a null string): the next one
                }
            }
            return null;
        }

        /// <summary>
        /// A legacy model of the test's own, at KeepAlive's opcode: since rewrite steps W3.2 and W3.8 (KeepAlive, the last
        /// one) the protocol project has no legacy server model left, so <see cref="ALegacyModel"/> is null and the legacy
        /// packet form is checked on this one in a registry of the test's own (as ParserDecodingTests does).
        /// </summary>
        [ZoneMessage(ZoneMessageOpcode.KeepAlive)]
        public sealed class LegacyNote : IWritable
        {
            public uint Value { get; set; }
            public void Write(GamePacketWriter writer) => writer.WriteU32(Value);
        }

        /// <summary>A legacy model gives what the world's EnqueueMessage queued: opcode and body (SendSelf: its size in front).</summary>
        [Fact]
        public void ALegacyPacket_IsTheOpcodeAndBody_AsBefore()
        {
            IWritable legacy = ALegacyModel();
            ZoneMessageRegistry registry = legacy == null ? ZoneMessageRegistry.Build(new[] { typeof(LegacyNote) }, Table) : ZoneMessageRegistry.Default;
            legacy ??= new LegacyNote { Value = 0x0A0B0C0D };
            ZoneMessageOpcode opcode = registry.LegacyOpcodes[legacy.GetType()];
            ZonePacket packet = ZonePacket.Of(legacy, registry);
            Assert.Null(packet.Header);
            Assert.Equal(opcode, packet.Opcode);
            Assert.Equal(Wire.Write(legacy), packet.Data);
            Assert.Equal(ZoneOpcodeCodec.GetOpcodeBytes(opcode).Concat(Wire.Write(legacy)).ToArray(),
                LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(legacy, registry));
            // SendSelfToClient, the one legacy model with its u32 size in front, is new-form since rewrite step W3.2: the
            // model writes the size itself, so its packet is the family header and that body.
            var sendSelf = new SendSelfToClient();
            ZonePacket self = ZonePacket.Of(sendSelf);
            Assert.Equal(ZoneFamilies.All[ZoneBase.SendSelfToClient].Header(0), self.Header);
            Assert.Equal(Wire.Write(sendSelf), self.Data);
            Assert.Equal((uint)self.Data.Length - 4u, BitConverter.ToUInt32(self.Data, 0));
            Assert.False(ZonePacket.TryOf(new Pair(), out _), "a type without [ZoneMessage]");
        }

        [Fact]
        public void ARawMessage_IsSentAsGiven()
        {
            ZonePacket packet = ZonePacket.Of(new RawZoneMessage { Opcode = ZoneMessageOpcode.ChatBase, Body = Wire.Hex("01 02") });
            Assert.Equal(ZoneMessageOpcode.ChatBase, packet.Opcode);
            Assert.Equal(Wire.Hex("13 00 01 02"), LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(packet));
        }

        public static class CrcHandler
        {
            public static Crc Last;
            [ZoneMessageHandler] public static void Seen(object session, Crc message) => Last = message;
        }

        /// <summary>The dispatcher hands a new-form model the body as it arrived (forwarded families pass these bytes on).</summary>
        [Fact]
        public void TheDispatcher_SetsTheModelsSource()
        {
            var dispatcher = new ZoneDispatcher<object>(TestRegistry(), new[] { typeof(CrcHandler) });
            byte[] packet = Wire.Hex("01 7F 03 44 33 22 11 EE");
            ZoneDispatch<object> result = dispatcher.Decode(null, packet, Direction.ToServer);
            result.Run(null);
            Assert.Equal(ZoneDispatchOutcome.Message, result.Outcome);
            Assert.Equal(Wire.Hex("44 33 22 11 EE"), CrcHandler.Last.Source.ToArray());
            Assert.Equal(1u, result.TrailingBytes);
        }

        /// <summary>session.Send queues the model's packet; SendToAll queues one packet, the same bytes, for every session.</summary>
        [Fact]
        public void SendToAll_SerializesOnce()
        {
            using var world = new FakeWorld();
            WorldSession a = world.Session(0x7001, "SendA");
            WorldSession b = world.Session(0x7002, "SendB");
            FakeWorld.Outgoing(a);
            FakeWorld.Outgoing(b);
            new[] { a.Player, b.Player }.SendToAll(new Crc { Value = 0x0A0B0C0D }, TestRegistry());
            ZonePacket first = Assert.Single(a.OutgoingPacketsForTests);
            ZonePacket second = Assert.Single(b.OutgoingPacketsForTests);
            Assert.Same(first, second);
            Assert.Equal(Wire.Hex("01 7F 03 0D 0C 0B 0A"), LandmarkEmulator.Protocol.Zone.ZoneWire.Encode(first));
            // One model to one session: the same packet a legacy model got from EnqueueMessage. No legacy server model is
            // left since rewrite step W3.8 (ALegacyModel is null), so then the alias is checked on a new-form model, which
            // it sends as Send does: family header and body.
            IWritable legacy = ALegacyModel() ?? InitializationParameters.Live();
            a.EnqueueMessage(legacy);
            ZonePacket enqueued = Assert.Single(a.OutgoingPacketsForTests.ToArray().Skip(1));
            Assert.Equal(enqueued.Data, ZonePacket.Of(legacy).Data);
            Assert.Equal(enqueued.Opcode, ZonePacket.Of(legacy).Opcode);
            Assert.Equal(enqueued.Header, ZonePacket.Of(legacy).Header);
        }
    }
}

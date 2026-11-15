namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// Client packets in their wire form (opcode bytes + body), for feeding through the real receive path with
    /// <see cref="FakeWorld.Feed(WorldSession, byte[], Channel)"/>.
    ///
    /// <para>Why tests feed wire bytes instead of calling a handler method: the server rework
    /// (docs/refactor-plan.md) moves handler methods between classes and turns raw sub-opcode switches into typed
    /// models. A test that calls <c>SomeHandler.HandleX(session, model)</c> breaks with every such move; a test that
    /// feeds the bytes the client sends goes through <c>WorldSession.FromClient</c> → opcode lookup → model read →
    /// handler dispatch exactly like the server does, and keeps working whatever the handler is called or wherever it
    /// lives.</para>
    /// </summary>
    public static class ZoneWire
    {
        /// <summary>
        /// The wire packet for <paramref name="opcode"/> with this body: the opcode bytes the server's codec writes
        /// (<see cref="ZoneOpcodeCodec.GetOpcodeBytes"/>, which is also the client's form; e.g. a u16 base such as
        /// <c>DD 00</c>, or PlayerUpdate's <c>26 00 ss 00 00 00</c>) followed by <paramref name="body"/>.
        /// Throws when the codec would not read the opcode back (<see cref="ZoneOpcodeCodec.GetOpcode"/>) as the same value
        /// and header length, so a test can never feed a packet that the server would route somewhere else.
        /// </summary>
        public static byte[] Of(ZoneMessageOpcode opcode, byte[] body)
        {
            byte[] header = ZoneOpcodeCodec.GetOpcodeBytes(opcode);
            byte[] wire = header.Concat(body ?? Array.Empty<byte>()).ToArray();
            (ZoneMessageOpcode? read, int length) = ZoneOpcodeCodec.GetOpcode(wire);
            if (read != opcode || length != header.Length)
                throw new InvalidOperationException($"{opcode} (wire {Convert.ToHexString(header)}) reads back as "
                    + $"{read?.ToString() ?? "nothing"} with a {length}-byte header: not a packet the server would route to it.");
            return wire;
        }

        /// <summary>
        /// The wire packet of the client message <typeparamref name="T"/> with this body. A legacy model
        /// (<c>[ZoneMessage(ZoneMessageOpcode.X)]</c>): its opcode's bytes, then <paramref name="body"/> (everything after the
        /// opcode bytes, sub-opcode included for the sub-request families). A new-form model
        /// (<c>[ZoneMessage(ZoneBase.X, sub, Direction)]</c>, Phase 4 core step 3): the family header with the model's own
        /// sub (<see cref="ZoneFamily.Header"/>; a sequence extra is 0), then <paramref name="body"/>, the model's body
        /// only. Either way it throws unless the server would hand the packet to <typeparamref name="T"/>: the legacy codec
        /// reads the opcode back, or the new-form registry finds <typeparamref name="T"/> at the header's place for a client
        /// packet (a <see cref="Direction.ToClient"/> model is no client packet).
        /// </summary>
        public static byte[] Of<T>(byte[] body) where T : IReadable
            => NewFormKey<T>() is ZoneMessageKey key ? OfNewForm<T>(key, body) : Of(LegacyOpcodeOf<T>(), body);

        /// <summary>As <see cref="Of{T}(byte[])"/>, with the body written by <paramref name="write"/>.</summary>
        public static byte[] Of<T>(Action<GamePacketWriter> write) where T : IReadable => Of<T>(Wire.Write(write));

        /// <summary>A packet of a u8 sub-opcode family (the legacy client message <typeparamref name="T"/>; the old example,
        /// ConstructionRequest, is retired): opcode bytes, the sub byte, then <paramref name="body"/>. A new-form model carries its
        /// sub in its header: use <see cref="Of{T}(byte[])"/> (this throws for one).</summary>
        public static byte[] Sub8<T>(byte sub, byte[] body) where T : IReadable
            => Of(LegacyOpcodeOf<T>(), new[] { sub }.Concat(body).ToArray());

        /// <summary>A packet of a u16 sub-opcode family (the legacy client message <typeparamref name="T"/>, e.g.
        /// <c>InventoryRequest</c>): opcode bytes, the sub as a little-endian u16, then <paramref name="body"/>. Legacy models
        /// only, as <see cref="Sub8{T}"/>.</summary>
        public static byte[] Sub16<T>(ushort sub, byte[] body) where T : IReadable
            => Of(LegacyOpcodeOf<T>(), BitConverter.GetBytes(sub).Concat(body).ToArray());

        /// <summary>
        /// The opcode <typeparamref name="T"/>'s packets start with: a legacy model's <c>[ZoneMessage]</c> opcode (what the
        /// message manager registers it under), or for a new-form model the legacy opcode its family header reads as
        /// (<see cref="ZoneOpcodeCodec.GetOpcode"/>, as <see cref="ZonePacket"/> names a new-form packet), so a test that
        /// compares opcodes keeps working when the family moves. Throws when the header reads as no opcode.
        /// </summary>
        public static ZoneMessageOpcode OpcodeOf<T>() where T : IReadable
        {
            if (NewFormKey<T>() is not ZoneMessageKey key)
                return LegacyOpcodeOf<T>();
            byte[] header = ZoneMessageRegistry.Default.Families[key.Family].Header(key.Sub ?? 0);
            return ZoneOpcodeCodec.GetOpcode(header).Item1
                ?? throw new InvalidOperationException($"{typeof(T).Name}: its header {Convert.ToHexString(header)} reads as no legacy opcode");
        }

        /// <summary>The new-form place of <typeparamref name="T"/>, or null for a legacy model.</summary>
        private static ZoneMessageKey? NewFormKey<T>()
        {
            ZoneMessageAttribute attribute = typeof(T).GetCustomAttribute<ZoneMessageAttribute>()
                ?? throw new InvalidOperationException($"{typeof(T).Name} has no [ZoneMessage] attribute");
            if (attribute.IsLegacy())
                return null;
            return ZoneMessageRegistry.Default.Keys.TryGetValue(typeof(T), out ZoneMessageKey key) ? key
                : throw new InvalidOperationException($"{typeof(T).Name}: a new-form model the protocol registry does not know");
        }

        /// <summary>The legacy <c>[ZoneMessage]</c> opcode of <typeparamref name="T"/>; throws for a new-form model.</summary>
        private static ZoneMessageOpcode LegacyOpcodeOf<T>()
        {
            ZoneMessageAttribute attribute = typeof(T).GetCustomAttribute<ZoneMessageAttribute>()
                ?? throw new InvalidOperationException($"{typeof(T).Name} has no [ZoneMessage] attribute");
            if (!attribute.IsLegacy())
                throw new InvalidOperationException($"{typeof(T).Name} is a new-form model: its header carries its sub, so build "
                    + "its packet with ZoneWire.Of<T>(body)");
            return attribute.Opcode;
        }

        /// <summary>The family header of <paramref name="key"/> and the body, checked the way the dispatcher reads it back.</summary>
        private static byte[] OfNewForm<T>(ZoneMessageKey key, byte[] body)
        {
            ZoneMessageRegistry registry = ZoneMessageRegistry.Default;
            ZoneFamily family = registry.Families[key.Family];
            byte[] wire = family.Header(key.Sub ?? 0).Concat(body ?? Array.Empty<byte>()).ToArray();
            bool read = family.TryReadHeader(wire, out uint sub, out _);
            uint? place = family.Width == SubWidth.None ? null : sub;
            if (!read || !registry.TryGetModel(new ZoneMessageKey(key.Family, place, Direction.ToServer), out Type type) || type != typeof(T))
                throw new InvalidOperationException($"{typeof(T).Name} ({key}, wire {Convert.ToHexString(wire[..family.HeaderLength])}) "
                    + "is not a client packet the dispatcher would read as this model.");
            return wire;
        }
    }
}

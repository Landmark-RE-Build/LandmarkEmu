// The capture parser's zone decoding through the protocol registry (rewrite step W0.6, docs/refactor-plan.md
// "Packet models").
namespace LandmarkEmulator.Parser
{
    /// <summary>
    /// Reads the model of one captured zone packet, the server's way, without the world server: the protocol project's
    /// registry (<see cref="ZoneMessageRegistry.Default"/>) through the same dispatcher the world uses, keyed by direction.
    /// A family with a new-form model in that direction is read by it (client packets as ToServer, server packets as
    /// ToClient); every other packet by the legacy model of its opcode, read the capture's way
    /// (<see cref="CaptureReading.Read"/>). Legacy models have no direction, so they read both ways, as before.
    /// </summary>
    public static class ZoneDecoding
    {
        private static readonly Lazy<ZoneDispatcher<object>> dispatcher
            = new(() => new ZoneDispatcher<object>(ZoneMessageRegistry.Default, Type.EmptyTypes));

        /// <summary>
        /// The model of <paramref name="data"/> (a whole zone packet), read; null when no model reads it. A read failure
        /// throws (the caller logs it). <paramref name="opcode"/> / <paramref name="offset"/>: the legacy codec's reading
        /// of the packet (<see cref="ZoneOpcodeCodec.GetOpcode"/>), which the caller has already made for its log line.
        /// </summary>
        public static IReadable Decode(byte[] data, bool fromClient, ZoneMessageOpcode? opcode, int offset)
            => Decode(dispatcher.Value, ZoneMessageRegistry.Default, data, fromClient, opcode, offset);

        /// <summary><see cref="Decode(byte[], bool, ZoneMessageOpcode?, int)"/> with the new-form models of another
        /// registry (tests); the legacy models are that registry's when it has any, else the protocol project's (rewrite
        /// step W3.8: a test pins the legacy path with a legacy model of its own, so no real family has to stay legacy
        /// for it).</summary>
        public static IReadable Decode(ZoneMessageRegistry registry, byte[] data, bool fromClient, ZoneMessageOpcode? opcode, int offset)
            => Decode(new ZoneDispatcher<object>(registry, Type.EmptyTypes), registry.LegacyFactories.Count > 0 ? registry : ZoneMessageRegistry.Default,
                data, fromClient, opcode, offset);

        private static IReadable Decode(ZoneDispatcher<object> newForm, ZoneMessageRegistry legacyModels, byte[] data, bool fromClient,
            ZoneMessageOpcode? opcode, int offset)
        {
            ZoneDispatch<object> packet = newForm.Decode(null, data, fromClient ? Direction.ToServer : Direction.ToClient);
            switch (packet.Outcome)
            {
                case ZoneDispatchOutcome.Message:
                case ZoneDispatchOutcome.NoHandler:
                    return (IReadable)packet.Message;
                case ZoneDispatchOutcome.Unreadable:
                    throw packet.Error;
                case ZoneDispatchOutcome.ShortHeader:
                    throw new InvalidDataException($"shorter than the {packet.Family.Base} header ({packet.Family.HeaderLength} bytes)");
            }
            if (opcode is not ZoneMessageOpcode legacy
                || !legacyModels.LegacyFactories.TryGetValue(legacy, out ZoneMessageRegistry.LegacyEntry entry))
                return null;
            IReadable message = entry.Factory();
            CaptureReading.Read(message, new GamePacketReader(new Span<byte>(data, offset, data.Length - offset).ToArray()));
            return message;
        }
    }
}

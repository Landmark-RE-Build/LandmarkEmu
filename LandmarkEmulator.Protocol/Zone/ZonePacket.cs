namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// A zone packet as the server queues it: the opcode and the serialized body (from a model, written here, with
    /// its u32 length in front when the model asks for it; or bytes as given). A new-form model's packet carries its
    /// header bytes (<see cref="Header"/>, from the family table), which are what is written; its opcode is only the legacy
    /// name of that header. Its bytes never change once built, so one packet can be queued for many sessions
    /// (<see cref="Of"/>: serialize once, send to many).
    /// </summary>
    public class ZonePacket
    {
        /// <summary>
        /// Total size including the header and payload.
        /// </summary>
        public uint Size { get; protected set; }
        public ZoneMessageOpcode Opcode { get; protected set; }
        public bool PrependSize { get; protected set; }

        public byte[] Data { get; protected set; }

        /// <summary>The header of a new-form packet (base, extras, sub); null for a legacy one, whose header is the
        /// opcode codec's bytes of <see cref="Opcode"/>.</summary>
        public byte[] Header { get; protected set; }

        public ZonePacket(ZoneMessageOpcode opcode, byte[] data)
        {
            Opcode = opcode;

            var reader = new GamePacketReader(data);
            Data = reader.ReadBytes(reader.BytesRemaining);
            Size = (uint)Data.Length;
        }

        public ZonePacket(ZoneMessageOpcode opcode, IWritable message, bool prependSize = false)
        {
            Opcode = opcode;
            PrependSize = prependSize;

            List<byte> data = new();
            var writer = new GamePacketWriter(data);
            message.Write(writer);

            if (prependSize)
            {
                List<byte> prependData = new();
                var prependWriter = new GamePacketWriter(prependData);
                prependWriter.Write((uint)data.Count);
                prependData.AddRange(data);
                data = prependData;
            }

            Data = data.ToArray();
            Size = (uint)Data.Length;
        }

        /// <summary>
        /// A new-form packet: its header bytes and its body. <see cref="Opcode"/> is the legacy opcode the header starts
        /// with (<see cref="ZoneOpcodeCodec.GetOpcode"/>'s reading of it; 0 when the enum has none), so the send path's
        /// opcode checks and log lines treat a family that moved to its models as before (rewrite step W0.7); what is
        /// written is <see cref="Header"/>.
        /// </summary>
        public ZonePacket(byte[] header, byte[] data)
        {
            Header = header;
            Opcode = ZoneOpcodeCodec.GetOpcode(header).Item1 ?? default;
            Data = data;
            Size = (uint)Data.Length;
        }

        /// <summary>
        /// The packet of <paramref name="message"/>, serialized once: a new-form model with its family header, a legacy
        /// one with its opcode (and its size in front when its [ZoneMessage] asks for it, as the world's EnqueueMessage
        /// does), a <see cref="RawZoneMessage"/> as given. Throws for a model the registry does not know.
        /// </summary>
        public static ZonePacket Of(IWritable message, ZoneMessageRegistry registry = null)
            => TryOf(message, out ZonePacket packet, registry) ? packet
                : throw new InvalidOperationException($"{message.GetType().Name} has no [ZoneMessage]");

        /// <summary><see cref="Of"/>; false for a model the registry does not know.</summary>
        public static bool TryOf(IWritable message, out ZonePacket packet, ZoneMessageRegistry registry = null)
        {
            registry ??= ZoneMessageRegistry.Default;
            packet = null;
            if (message is RawZoneMessage raw)
                packet = new ZonePacket(raw.Opcode, raw.Body);
            else if (registry.Keys.TryGetValue(message.GetType(), out ZoneMessageKey key))
            {
                var writer = new GamePacketWriter();
                message.Write(writer);
                // A sequenced family's header carries the model's sequence (IZoneSequenced; 0 for any other model).
                uint sequence = message is IZoneSequenced sequenced ? sequenced.Sequence : 0;
                packet = new ZonePacket(registry.Families[key.Family].Header(key.Sub ?? 0, sequence), writer.ToArray());
            }
            else if (registry.LegacyOpcodes.TryGetValue(message.GetType(), out ZoneMessageOpcode opcode))
                packet = new ZonePacket(opcode, message,
                    registry.LegacyFactories.TryGetValue(opcode, out ZoneMessageRegistry.LegacyEntry entry) && entry.PrependSize);
            return packet != null;
        }
    }
}

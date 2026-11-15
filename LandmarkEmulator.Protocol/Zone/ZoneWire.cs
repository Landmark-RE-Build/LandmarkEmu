// A model as whole wire bytes (rewrite step W0.5, docs/refactor-plan.md "Packet models").
namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// A packet model as the bytes the client gets: header (legacy opcode bytes, or the new form's family header) and
    /// body, serialized once. For the services that hand a zone packet to the gateway whole (TunnelToExternal) and for
    /// tools; the world server queues <see cref="ZonePacket"/>s instead.
    /// </summary>
    public static class ZoneWire
    {
        /// <summary>The whole packet of <paramref name="message"/> (<see cref="ZonePacket.Of"/>'s header and body).</summary>
        public static byte[] Encode(IWritable message, ZoneMessageRegistry registry = null) => Encode(ZonePacket.Of(message, registry));

        /// <summary>The whole packet: its header (the new form's, or the codec's bytes of the legacy opcode) and its body.</summary>
        public static byte[] Encode(ZonePacket packet)
        {
            byte[] header = packet.Header ?? ZoneOpcodeCodec.GetOpcodeBytes(packet.Opcode);
            var wire = new byte[header.Length + packet.Data.Length];
            header.CopyTo(wire, 0);
            packet.Data.CopyTo(wire, header.Length);
            return wire;
        }
    }
}

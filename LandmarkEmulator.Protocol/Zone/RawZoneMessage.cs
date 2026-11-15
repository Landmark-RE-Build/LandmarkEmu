// A zone packet given as bytes (rewrite step W0.5, docs/refactor-plan.md "Packet models").
namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// An opcode and a body as bytes, sent as given (<c>ZonePacket.Of</c>, then <c>Send</c>): for developer tools (raw
    /// packet commands), capture replays and the tests, never for game code, which sends models. Since rewrite step W3.6
    /// the world's raw enqueue API (<c>EnqueueMessage(opcode, bytes)</c>, <c>SendRaw</c>) is internal, so this is the one
    /// public way to send bytes; the raw-site ratchet counts every <c>new RawZoneMessage</c> outside the protocol project
    /// (kind raw-message), and a site that needs one goes on its allow-list
    /// (LandmarkEmulator.Tests/Architecture/raw-packet-allowlist.txt) with the reason.
    /// </summary>
    public sealed class RawZoneMessage : IWritable
    {
        public ZoneMessageOpcode Opcode { get; set; }

        public byte[] Body { get; set; } = Array.Empty<byte>();

        public void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}

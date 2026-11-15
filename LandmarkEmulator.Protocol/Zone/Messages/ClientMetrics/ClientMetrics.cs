// ClientMetrics 0x6B (C→S, no sub): frame-rate and performance statistics (rewrite Phase 4 lane L12, the per-family
// recipe in docs/packets/recipe.md; the legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketClientMetrics, family 0x6B without a sub, client → server: frame-rate and performance statistics, sent
    /// periodically. Not decoded; no reply (Network/Handlers/Core/ClientStateHandler).
    /// <para>The body is kept whole (<see cref="Body"/>), as the server always read it.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ClientMetrics, Direction.ToServer)]
    public sealed class ClientMetrics : ZoneMessage
    {
        /// <summary>The whole body (not decoded).</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}

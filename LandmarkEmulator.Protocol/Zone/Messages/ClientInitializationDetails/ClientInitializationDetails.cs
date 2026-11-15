// ClientInitializationDetails 0xA2 (C→S, no sub): client start-up details (rewrite Phase 4 lane L12, the per-family
// recipe in docs/packets/recipe.md; the legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketClientInitializationDetails, family 0xA2 without a sub, client → server: client start-up details. Not
    /// decoded; no reply (Network/Handlers/Core/ClientStateHandler).
    /// <para>The body is kept whole (<see cref="Body"/>), as the server always read it.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ClientInitializationDetails, Direction.ToServer)]
    public sealed class ClientInitializationDetails : ZoneMessage
    {
        /// <summary>The whole body (not decoded).</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}

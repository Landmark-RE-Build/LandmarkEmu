// SetLocale 0x5B (C→S, no sub): the client's language (rewrite Phase 4 lane L12, the per-family recipe in
// docs/packets/recipe.md; the legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketSetLocale, family 0x5B without a sub, client → server (StringFixed&lt;8&gt;, once per world entry; no S→C
    /// SetLocale exists): the client's language. The world hands the body to the world-channel back end
    /// (IWorldChannelService.SetLocale); the world channel process reads the same model (LandmarkEmulator.WorldChannel/Sinks).
    /// <para>The body is kept whole (<see cref="Body"/>), as the server always read it.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.SetLocale, Direction.ToServer)]
    public sealed class SetLocale : ZoneMessage
    {
        /// <summary>The whole body (not decoded).</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}

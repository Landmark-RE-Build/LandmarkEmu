// PlayerUpdateManagedPosition 0xC7 (C→S, no sub): the position of an entity the client drives (rewrite Phase 4 lane
// L12, the per-family recipe in docs/packets/recipe.md; the legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerUpdateManagedPosition, family 0xC7 without a sub, client → server: the position of an entity the client
    /// drives itself (seen while a prop is held for placement: transient id, then position data). Not decoded and not
    /// relayed; the prop's final place arrives with PropBase Save (Network/Handlers/Core/PlayerUpdateManagedPositionHandler).
    /// <para>The body is kept whole (<see cref="Body"/>), as the server always read it.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdateManagedPosition, Direction.ToServer)]
    public sealed class PlayerUpdateManagedPosition : ZoneMessage
    {
        /// <summary>The whole body (not decoded).</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}

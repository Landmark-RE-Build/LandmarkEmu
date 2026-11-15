// PlayerUpdate 0x26 sub 0x71 (C→S): BindingCustomization (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; a legacy model that skipped the body before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// BindingCustomization, PlayerUpdate 0x26 sub 0x71, C→S: the player's key bindings. The client keeps them locally, so
    /// the server stores nothing and the body is not decoded (<see cref="Tail"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.BindingCustomization, Direction.ToServer)]
    public sealed class PlayerUpdateBindingCustomization : ZoneMessage
    {
        /// <summary>The body, not decoded.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

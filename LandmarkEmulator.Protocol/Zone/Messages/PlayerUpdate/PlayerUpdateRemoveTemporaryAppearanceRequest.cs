// PlayerUpdate 0x26 sub 0x0A (C→S): RemoveTemporaryAppearance (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; a raw-body model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RemoveTemporaryAppearance, PlayerUpdate 0x26 sub 0x0A, C→S (client FUN_143303a20): the player drops a temporary
    /// look (an admin's /setmodel, Game.Characters.TemporaryAppearance). Layout: <c>{u64 character}</c>; the server never
    /// read it (the sender is the character), so the whole body is the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.RemoveTemporaryAppearance, Direction.ToServer)]
    public sealed class PlayerUpdateRemoveTemporaryAppearanceRequest : ZoneMessage
    {
        /// <summary>The body (u64 character), not read.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

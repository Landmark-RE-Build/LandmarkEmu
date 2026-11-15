// PlayerUpdate 0x26 sub 0x3B (C→S): the death window's respawn choice (rewrite Phase 5 wave D1 lane L9, the per-family
// recipe in docs/packets/recipe.md; a legacy-form model before, the PlayerUpdateRespawnWire opcode).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerUpdate 0x3B Respawn from the death window (client FUN_143387xxx): u32 respawn type (10 revive here,
    /// 11/12 nearest safe point / hub), then a location id and a value we don't need. Layout: <c>{u32 type, ...}</c>.
    /// Strict, as the legacy reader was: a body shorter than the type throws (the dispatcher drops it with a warning);
    /// the bytes after the type were read and ignored, so they are the <see cref="Tail"/>. Handled by
    /// Game.Combat.Health.HandleRespawn.
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.Respawn, Direction.ToServer)]
    public sealed class PlayerUpdateRespawn : ZoneMessage
    {
        /// <summary>The respawn type (10 revive here, 11 / 12 nearest safe point / hub).</summary>
        public uint Type { get; set; }

        /// <summary>Everything after the type (a location id and a value the server does not use).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Type = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Type);
            writer.WriteBytes(Tail);
        }
    }
}

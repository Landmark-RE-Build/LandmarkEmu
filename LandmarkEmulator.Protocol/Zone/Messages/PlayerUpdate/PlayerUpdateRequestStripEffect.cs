// PlayerUpdate 0x26 sub 0x18 (C→S): RequestStripEffect (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; a raw-body model whose handler read the u32 by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RequestStripEffect, PlayerUpdate 0x26 sub 0x18, C→S (Lua RequestStripEffect FUN_143520c70 → FUN_142ca2be0): the
    /// player drops one of their own effects, as the buff bar's cancel button does. Layout: <c>{u32 effect}</c> (a u64
    /// key form is accepted too: only its low u32 is the effect). Handled by Game.Combat.Buffs.Cancel.
    /// <para>Lenient, as the server always took it: a body shorter than the u32 is <see cref="ZoneMessage.Truncated"/>
    /// (kept whole as the <see cref="Tail"/>; nothing is cancelled); bytes after the effect are the Tail.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.RequestStripEffect, Direction.ToServer)]
    public sealed class PlayerUpdateRequestStripEffect : ZoneMessage
    {
        /// <summary>The effect to drop.</summary>
        public uint Effect { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 4)
                Truncated = true;
            else
                Effect = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // A short body: nothing but the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
                writer.WriteU32(Effect);
            writer.WriteBytes(Tail);
        }
    }
}

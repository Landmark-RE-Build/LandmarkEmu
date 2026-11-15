// CombatBase 0x24 sub 2 (C→S): /attack on a target (rewrite Phase 4 lane L9; read by hand in CombatHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CombatAutoAttackTarget (CombatPacketAutoAttackTarget), 0x24 sub 2, C→S: the engine's auto-attack, sent by the typed
    /// command /attack Name (CommandAttack 0.695 FUN_1433a1a90; writer FUN_1433ca3e0) [P]. Layout: <c>{u64 target}</c>.
    /// No Landmark source gives /attack a meaning [I]: the server logs it and answers nothing
    /// (Network.Handlers.CombatHandler).
    /// <para>Lenient, as the server always read it: a body shorter than the guid reads as target 0 and sets
    /// <see cref="ZoneMessage.Truncated"/> (its bytes stay in <see cref="Tail"/>); bytes after the guid, never read, are
    /// the <see cref="Tail"/> too.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Combat, CombatSub.AutoAttackTarget, Direction.ToServer)]
    public sealed class CombatAutoAttackTarget : ZoneMessage
    {
        /// <summary>The character the command named (0 when the body is too short for it).</summary>
        public ulong Target { get; set; }

        /// <summary>The bytes the server never read (all of a body shorter than the guid).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (!reader.TryReadU64(out ulong target))
                Truncated = true;
            Target = target;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
                writer.WriteU64(Target);
            writer.WriteBytes(Tail);
        }
    }
}

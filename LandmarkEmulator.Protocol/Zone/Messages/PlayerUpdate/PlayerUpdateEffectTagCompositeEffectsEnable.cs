// PlayerUpdate 0x26 sub 0x1F (S→C): composite effects on (rewrite Phase 4 lane L12; written by hand in Game/Sessions/ZoneIn
// before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerUpdate EffectTagCompositeEffectsEnable (S→C, 0x26 sub 0x1F, u32 sub): layout <c>{bool enabled}</c> (dispatcher
    /// case 0x1e → the 0.695 client's reader; 0.589 FUN_142bb2520: one bool after the sub, consumed exactly) [P]. The old 4-byte
    /// opcode + captured "00 00 01" was dropped by the reader (docs/unknowns.md). Sent by Game/Sessions/ZoneIn at the
    /// first ClientIsReady with true.
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.EffectTagCompositeEffectsEnable, Direction.ToClient)]
    public sealed class PlayerUpdateEffectTagCompositeEffectsEnable : ZoneMessage
    {
        /// <summary>Composite effects on (true from the server).</summary>
        public bool Enabled { get; set; } = true;

        public override void Read(GamePacketReader reader) => Enabled = reader.ReadBool();

        public override void Write(GamePacketWriter writer) => writer.WriteBool(Enabled);
    }
}

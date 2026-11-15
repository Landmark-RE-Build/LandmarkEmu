// Ability 0x27 sub 0x17 (C→S): a reticle ability's aim data (rewrite Phase 4 lane L9; a legacy-form model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Abilities 0x27 sub 0x17 DelayedTargetInfo {u32 ability, target point...}: aim data a reticle ability (e.g. 799, the
    /// six-shooters) sends after its cast; the server already takes the aim from the cast itself (AimRay).
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.DelayedTargetInfo, Direction.ToServer)]
    public sealed class AbilityDelayedTargetInfo : ZoneMessage
    {
        /// <summary>The aim data, not decoded (the server takes the aim from the cast itself).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

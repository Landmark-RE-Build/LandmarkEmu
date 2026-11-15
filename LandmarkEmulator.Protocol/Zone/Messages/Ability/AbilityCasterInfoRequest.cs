// Ability 0x27 sub 2 (C→S): a caster-info request (rewrite Phase 4 lane L9; a legacy-form model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Abilities 0x27 sub 2 (C→S) {u32 ability id}: the client wants an ability's caster info (range, cast time, costs)
    /// before it will use it. Answered in Game.Combat.CasterInfo.Answer (world server).
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.CasterInfoRequest, Direction.ToServer)]
    public sealed class AbilityCasterInfoRequest : ZoneMessage
    {
        /// <summary>
        /// The ability id: the 0.695 client sends it from FUN_142e234c0 when its caster-info cache (keyed by this id) has
        /// no entry for the ability [P].
        /// </summary>
        public uint AbilityId { get; set; }

        public override void Read(GamePacketReader reader) => AbilityId = reader.ReadU32();

        public override void Write(GamePacketWriter writer) => writer.WriteU32(AbilityId);
    }
}

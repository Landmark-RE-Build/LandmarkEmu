// Ability 0x27 sub 0x12 (S→C): an entity plays an animation facing a point (rewrite Phase 4 lane L9; sent by lane L3's
// Props.PlayModeVisibility and by L10's Creatures and emotes).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AbilityPlayAnim (Abilities 0x27 sub 0x12), S→C (handler 0.695 FUN_142e1b9d0) [P]. Layout: <c>{header, u64 entity,
    /// u32 animation, f32 x, f32 y, f32 z, f32 w}</c>. For any proxied entity, creature or prop (the client finds both by
    /// guid, FUN_142f85390): it turns the entity to face the point (heading only, FUN_142ec4e60) and plays the
    /// AnimationSelection (FUN_142dfc010). The server always sends w = 1. Sent for the creatures (Creatures.PlayAnimMessage),
    /// the Play Mode respawn point (Props.PlayModeVisibility) and the emotes (Emotes.AnimMessage).
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.PlayAnim, Direction.ToClient)]
    public sealed class AbilityPlayAnim : AbilityMessage
    {
        public AbilityPlayAnim() : base(AbilitySub.PlayAnim) { }

        public ulong Entity { get; set; }
        public uint Animation { get; set; }
        /// <summary>The point the entity turns to face.</summary>
        public System.Numerics.Vector3 Towards { get; set; }
        public float W { get; set; } = 1f;

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            Entity = reader.ReadU64();
            Animation = reader.ReadU32();
            Towards = new System.Numerics.Vector3(reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            W = reader.ReadF32();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteU64(Entity);
            writer.WriteU32(Animation);
            writer.WriteF32(Towards.X);
            writer.WriteF32(Towards.Y);
            writer.WriteF32(Towards.Z);
            writer.WriteF32(W);
        }
    }
}

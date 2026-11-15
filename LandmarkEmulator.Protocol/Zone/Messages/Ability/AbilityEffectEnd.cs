// Ability 0x27 sub 0xD (S→C): an effect taken off a character (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Buffs.cs and BlockStance.cs before; lane L5's harvest failure in Gathering.cs sends it since wave D).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EffectEnd (Abilities 0x27 sub 0xD), S→C (0.589 handler FUN_142d7aca0, the target's virtual +0x248, FUN_142f32a50;
    /// 0.695 reader FUN_142e02440) [P]. Layout: <c>{header, u64 key, u32 key, u32 effect id, u32, u64 +0x38, u64 target
    /// +0x40, u32, f32 fraction, u32 type, then unless the type is 1: u32 resource +0x54, u32 +0x58}</c> (leftover bytes
    /// drop the packet, so the two u32 are written only when the type is not 1). The client looks the effect up by its key
    /// {u64, u32, effect id} on the target and removes it (also its buff icon). When +0x38 is the player and the type is
    /// not 6 the client prints the harvest result (Game.Production.Gathering.HarvestFail, the type a reason there); 6 is a
    /// plain end (Game.Combat.Buffs, BlockStance).
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.EffectEnd, Direction.ToClient)]
    public sealed class AbilityEffectEnd : AbilityMessage
    {
        public AbilityEffectEnd() : base(AbilitySub.EffectEnd) { }

        /// <summary>The type of a plain end (no harvest result).</summary>
        public const uint PlainEnd = 6;

        /// <summary>The key's u64: the character carrying the effect.</summary>
        public ulong KeyCarrier { get; set; }
        /// <summary>The key's u32 (0 from the server).</summary>
        public uint KeyU32 { get; set; }
        public uint EffectId { get; set; }
        public uint Unknown0 { get; set; }
        /// <summary>+0x38: the player for a harvest result, else 0.</summary>
        public ulong U38 { get; set; }
        /// <summary>+0x40: the character whose effect list loses the effect.</summary>
        public ulong Target { get; set; }
        public uint Unknown1 { get; set; }
        public float Fraction { get; set; }
        /// <summary>The end's type (<see cref="PlainEnd"/>, or a harvest failure reason).</summary>
        public uint Type { get; set; } = PlainEnd;
        /// <summary>+0x54 (only when <see cref="Type"/> is not 1): the resource of a harvest result.</summary>
        public uint Resource { get; set; }
        /// <summary>+0x58 (only when <see cref="Type"/> is not 1).</summary>
        public uint U58 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            KeyCarrier = reader.ReadU64();
            KeyU32 = reader.ReadU32();
            EffectId = reader.ReadU32();
            Unknown0 = reader.ReadU32();
            U38 = reader.ReadU64();
            Target = reader.ReadU64();
            Unknown1 = reader.ReadU32();
            Fraction = reader.ReadF32();
            Type = reader.ReadU32();
            if (Type != 1)
            {
                Resource = reader.ReadU32();
                U58 = reader.ReadU32();
            }
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteU64(KeyCarrier);
            writer.WriteU32(KeyU32);
            writer.WriteU32(EffectId);
            writer.WriteU32(Unknown0);
            writer.WriteU64(U38);
            writer.WriteU64(Target);
            writer.WriteU32(Unknown1);
            writer.WriteF32(Fraction);
            writer.WriteU32(Type);
            if (Type != 1)
            {
                writer.WriteU32(Resource);
                writer.WriteU32(U58);
            }
        }
    }
}

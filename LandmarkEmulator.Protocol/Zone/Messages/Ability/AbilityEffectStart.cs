// Ability 0x27 sub 0xC (S→C): an effect put on a character (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Buffs.cs before, also sent by BlockStance.cs).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EffectStart (Abilities 0x27 sub 0xC), S→C (0.589 reader FUN_142d64890, handler FUN_142d7b690; 0.695 reader
    /// FUN_142e028b0, handler FUN_142e19660; the three 4 × u32 blocks are fixed-size, FUN_142c02830) [P]: puts the effect on
    /// a character (virtual +0x240), which <see cref="AbilityEffectEnd"/> needs to find before it removes anything. The
    /// key {u64, u32, effect id} is the carrier's own (each character's effect has its own key). The handler copies +0x38
    /// to the effect type +0x20, +0x110 / +0x114 / +0x118 to the effect's +0xa0 / +0xa4 / +0xa8 (the type's two
    /// parameters and a fade: a Block effect's full arc in degrees and height in metres, FUN_14354dc10; DetectCave's
    /// strength), +0xdc to the duration and +0xe0 to the start. Layout (client offsets): <c>{header, u64 key, u32 key,
    /// u32 effect id, u32 +0x34, u32 type +0x38, 4 × u32 +0x3c..+0x48, bool +0x4c, u32 +0x50, 4 × u32 +0x60, u32 +0x54,
    /// u64 caster +0x70, u64 carrier +0x78, u32 +0x80, 4 × u32, 4 × f32 rotation +0xa0, u32 animation type +0xb0, u64
    /// +0xb8, u32 +0xc0, 4 × f32 +0xf0, f32 +0x110, f32 +0x114, f32 +0x118, u32 +0x11c, u32 +0x120, 4 × f32 +0x100, 6 ×
    /// u32 (+0xd4, +0xc4, +0xd8, +0xc8, +0xcc, +0xd0), f32 duration +0xdc, u32 start +0xe0, bool +0xe4, u32 +0xe8}</c>.
    /// The server sends no animation (+0xb0 = 0), no ability (+0x48 = 0) and the identity rotation
    /// (Game.Combat.Buffs.CharacterEffectStart: the buff bar, the client effects such as DetectCave, the block stance).
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.EffectStart, Direction.ToClient)]
    public sealed class AbilityEffectStart : AbilityMessage
    {
        public AbilityEffectStart() : base(AbilitySub.EffectStart) { }

        /// <summary>The key's u64: the character carrying the effect.</summary>
        public ulong KeyCarrier { get; set; }
        /// <summary>The key's u32 (0 from the server).</summary>
        public uint KeyU32 { get; set; }
        public uint EffectId { get; set; }
        public uint U34 { get; set; }
        /// <summary>+0x38: the effect type (the hash of its type name, e.g. DetectCave, Block; 0 for a buff icon).</summary>
        public uint Type { get; set; }
        public uint U3c { get; set; }
        public uint U40 { get; set; }
        public uint U44 { get; set; }
        /// <summary>+0x48: the ability (0 from the server).</summary>
        public uint U48 { get; set; }
        public bool B4c { get; set; }
        public uint U50 { get; set; }
        public uint U60 { get; set; }
        public uint U64 { get; set; }
        public uint U68 { get; set; }
        public uint U6c { get; set; }
        public uint U54 { get; set; }
        /// <summary>+0x70: the caster (the carrier, from the server).</summary>
        public ulong Caster { get; set; }
        /// <summary>+0x78: the character carrying the effect.</summary>
        public ulong Carrier { get; set; }
        public uint U80 { get; set; }
        /// <summary>The second 4 × u32 block (offsets not traced).</summary>
        public uint Block2A { get; set; }
        public uint Block2B { get; set; }
        public uint Block2C { get; set; }
        public uint Block2D { get; set; }
        /// <summary>+0xa0: the rotation (identity from the server).</summary>
        public Quaternion Rotation { get; set; } = Quaternion.Identity;
        /// <summary>+0xb0: the animation type (0 = none).</summary>
        public uint AnimationType { get; set; }
        public ulong Ub8 { get; set; }
        public uint Uc0 { get; set; }
        public Vector4 Vf0 { get; set; }
        /// <summary>+0x110 → effect +0xa0: the type's first parameter (Block: the full arc, degrees).</summary>
        public float Arc { get; set; }
        /// <summary>+0x114 → effect +0xa4: the type's second parameter (Block: height, m; DetectCave: strength).</summary>
        public float Strength { get; set; }
        /// <summary>+0x118 → effect +0xa8: the fade (DetectCave).</summary>
        public float Fade { get; set; }
        public uint U11c { get; set; }
        public uint U120 { get; set; }
        public Vector4 V100 { get; set; }
        public uint Ud4 { get; set; }
        public uint Uc4 { get; set; }
        public uint Ud8 { get; set; }
        public uint Uc8 { get; set; }
        public uint Ucc { get; set; }
        public uint Ud0 { get; set; }
        /// <summary>+0xdc → effect +0x68: the duration, seconds.</summary>
        public float Seconds { get; set; }
        /// <summary>+0xe0 → effect +0x40: the start (server clock, ms).</summary>
        public uint StartMs { get; set; }
        public bool Be4 { get; set; }
        public uint Ue8 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            KeyCarrier = reader.ReadU64();
            KeyU32 = reader.ReadU32();
            EffectId = reader.ReadU32();
            U34 = reader.ReadU32();
            Type = reader.ReadU32();
            U3c = reader.ReadU32();
            U40 = reader.ReadU32();
            U44 = reader.ReadU32();
            U48 = reader.ReadU32();
            B4c = reader.ReadBool();
            U50 = reader.ReadU32();
            U60 = reader.ReadU32();
            U64 = reader.ReadU32();
            U68 = reader.ReadU32();
            U6c = reader.ReadU32();
            U54 = reader.ReadU32();
            Caster = reader.ReadU64();
            Carrier = reader.ReadU64();
            U80 = reader.ReadU32();
            Block2A = reader.ReadU32();
            Block2B = reader.ReadU32();
            Block2C = reader.ReadU32();
            Block2D = reader.ReadU32();
            Rotation = new Quaternion(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            AnimationType = reader.ReadU32();
            Ub8 = reader.ReadU64();
            Uc0 = reader.ReadU32();
            Vf0 = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            Arc = reader.ReadF32();
            Strength = reader.ReadF32();
            Fade = reader.ReadF32();
            U11c = reader.ReadU32();
            U120 = reader.ReadU32();
            V100 = new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
            Ud4 = reader.ReadU32();
            Uc4 = reader.ReadU32();
            Ud8 = reader.ReadU32();
            Uc8 = reader.ReadU32();
            Ucc = reader.ReadU32();
            Ud0 = reader.ReadU32();
            Seconds = reader.ReadF32();
            StartMs = reader.ReadU32();
            Be4 = reader.ReadBool();
            Ue8 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteU64(KeyCarrier);
            writer.WriteU32(KeyU32);
            writer.WriteU32(EffectId);
            writer.WriteU32(U34);
            writer.WriteU32(Type);
            writer.WriteU32(U3c);
            writer.WriteU32(U40);
            writer.WriteU32(U44);
            writer.WriteU32(U48);
            writer.WriteBool(B4c);
            writer.WriteU32(U50);
            writer.WriteU32(U60);
            writer.WriteU32(U64);
            writer.WriteU32(U68);
            writer.WriteU32(U6c);
            writer.WriteU32(U54);
            writer.WriteU64(Caster);
            writer.WriteU64(Carrier);
            writer.WriteU32(U80);
            writer.WriteU32(Block2A);
            writer.WriteU32(Block2B);
            writer.WriteU32(Block2C);
            writer.WriteU32(Block2D);
            writer.WriteF32(Rotation.X);
            writer.WriteF32(Rotation.Y);
            writer.WriteF32(Rotation.Z);
            writer.WriteF32(Rotation.W);
            writer.WriteU32(AnimationType);
            writer.WriteU64(Ub8);
            writer.WriteU32(Uc0);
            writer.WriteF32(Vf0.X);
            writer.WriteF32(Vf0.Y);
            writer.WriteF32(Vf0.Z);
            writer.WriteF32(Vf0.W);
            writer.WriteF32(Arc);
            writer.WriteF32(Strength);
            writer.WriteF32(Fade);
            writer.WriteU32(U11c);
            writer.WriteU32(U120);
            writer.WriteF32(V100.X);
            writer.WriteF32(V100.Y);
            writer.WriteF32(V100.Z);
            writer.WriteF32(V100.W);
            writer.WriteU32(Ud4);
            writer.WriteU32(Uc4);
            writer.WriteU32(Ud8);
            writer.WriteU32(Uc8);
            writer.WriteU32(Ucc);
            writer.WriteU32(Ud0);
            writer.WriteF32(Seconds);
            writer.WriteU32(StartMs);
            writer.WriteBool(Be4);
            writer.WriteU32(Ue8);
        }
    }
}

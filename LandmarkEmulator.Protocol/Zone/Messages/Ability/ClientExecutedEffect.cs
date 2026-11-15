// One ClientExecutedEffectData record of the Ability 0x27 caster info (rewrite Phase 4 lane L9; in AbilityMessages.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One ClientExecutedEffectData element of the caster info (reply +0xf8, reader FUN_142e04680, element FUN_142e03a00):
    /// 14 × 4 bytes, <c>{u32 0, u32 type hash, u32 0, 9 × f32, u32 0, u32 0}</c> [P]. The game's movement effects
    /// (Game.Combat.MovementEffects.Effect, OPEN-LEADS L160) are these records with their values filled in.
    /// </summary>
    public class ClientExecutedEffect : IWritable
    {
        public uint Type;
        /// <summary>+0x0c..+0x2c: parameter ids (as floats) and durations.</summary>
        public readonly float[] Values = new float[9];
        /// <summary>+0x00, +0x08, +0x30, +0x34: 0 from the server.</summary>
        public uint U0, U8, U30, U34;

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(U0);
            writer.WriteU32(Type);
            writer.WriteU32(U8);
            foreach (float v in Values)
                writer.WriteF32(v);
            writer.WriteU32(U30);
            writer.WriteU32(U34);
        }

        /// <summary>The mirror of <see cref="Write"/> (the caster info's Read).</summary>
        public void Read(GamePacketReader reader)
        {
            U0 = reader.ReadU32();
            Type = reader.ReadU32();
            U8 = reader.ReadU32();
            for (int i = 0; i < Values.Length; i++)
                Values[i] = reader.ReadF32();
            U30 = reader.ReadU32();
            U34 = reader.ReadU32();
        }
    }
}

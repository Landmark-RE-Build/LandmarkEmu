// One ClientExecutedTargeterData record of the Ability 0x27 caster info (rewrite Phase 4 lane L9; in AbilityMessages.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One ClientExecutedTargeterData element of the caster info (OPEN-LEADS L170). Wire order (FUN_142e03c60) [P]: u32 +0x00,
    /// u32 +0x04, u32 +0x08, u32 +0x0c, u32 +0x14, u32 +0x10, u32 +0x18 … +0x28, then List&lt;ShapeDefinition&gt; (u32 count;
    /// FUN_142e047c0 / element FUN_142e03e60). What the client does with each field [P use, 0.695 decompile]:
    /// <list type="bullet">
    /// <item>+0x00 <see cref="Id"/>: echoed in ClientTargeterFindTarget 0x27/0x24 and ClientTargeterEnd 0x27/0x23.</item>
    /// <item>+0x04 <see cref="Type"/>: the ObjectFactory key (looked up as value ^ 0xA142E048, registered the same way in
    /// FUN_142e081c0): <see cref="Sweep"/> 0xDEECF7D8 (ClientExecutedTargeterSweep), <see cref="Block"/> 0xCC82431F
    /// (ClientExecutedTargeterBlock). An unknown type builds nothing.</item>
    /// <item>+0x08 <see cref="Origin"/>: where the targeter is anchored (FUN_14354d880): 1 = the caster's position, 3 = a
    /// point on the camera line, anything else = the cast's aim point.</item>
    /// <item>+0x0c <see cref="Follow"/>: 2 = the anchor is taken again on every update (FUN_14354d190 / FUN_14354cda0).</item>
    /// <item>+0x10 <see cref="MaxTargets"/> (u32): FindTarget is sent only while fewer opponents than this were hit
    /// (FUN_14354e800; 0 = no limit).</item>
    /// <item>+0x14 <see cref="Delay"/> (f32, s): the targeter starts this long after the cast start plus the record's
    /// +0x148 (reply +0x74, FUN_142e16cb0) (FUN_14354ebb0).</item>
    /// <item>+0x18 <see cref="Duration"/> (f32, s): it runs this long, then ends and sends ClientTargeterEnd
    /// (FUN_14354e9b0 → slot 5 FUN_14354d640).</item>
    /// <item>+0x1c / +0x20 <see cref="StartAngle"/> / <see cref="EndAngle"/> (f32, degrees): over the duration the sweep
    /// moves linearly from one to the other; each update tests the angle swept since the last one against every
    /// character's bounds, measured round the caster's up axis from its facing (FUN_14354e3a0 → FUN_142eaae30, atan2,
    /// × 57.2958).</item>
    /// <item>+0x24 <see cref="RehitSeconds"/> (f32, s): a character already hit is reported again only after this long
    /// (HitTracker, × 1000 ms).</item>
    /// <item>+0x28 <see cref="Radius"/> (f32, m): the Sweep's sphere query round the anchor (FUN_142b946b0, a float radius
    /// as its other callers pass).</item>
    /// <item>Shapes: read by the Block targeter only (FUN_143c22990 / FUN_143c24d40: kind +0x10 1 sphere radius +0x30 [P],
    /// 2 box of half sizes +0x34 / +0x38 / +0x30, 3 a cached physics shape, 4 a capsule [names I]; offsets +0x20..+0x28, yaw +0x2c, sizes +0x30..+0x38); the Sweep never reads them. Not sent (count 0).</item>
    /// </list>
    /// +0x08 … +0x0c are u32; the other fields after +0x10 are read as floats.
    /// </summary>
    public sealed class ClientExecutedTargeter
    {
        public const uint Sweep = 0xDEECF7D8, Block = 0xCC82431F;

        public uint Id { get; set; }
        public uint Type { get; set; }
        public uint Origin { get; set; }
        public uint Follow { get; set; }
        public float Delay { get; set; }
        public uint MaxTargets { get; set; }
        public float Duration { get; set; }
        public float StartAngle { get; set; }
        public float EndAngle { get; set; }
        public float RehitSeconds { get; set; }
        public float Radius { get; set; }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Id);
            writer.WriteU32(Type);
            writer.WriteU32(Origin);
            writer.WriteU32(Follow);
            writer.WriteF32(Delay);       // +0x14 (before +0x10 on the wire)
            writer.WriteU32(MaxTargets);  // +0x10
            writer.WriteF32(Duration);
            writer.WriteF32(StartAngle);
            writer.WriteF32(EndAngle);
            writer.WriteF32(RehitSeconds);
            writer.WriteF32(Radius);
            writer.WriteU32(0u);          // List<ShapeDefinition>: none (the Sweep reads none)
        }

        /// <summary>The mirror of <see cref="Write"/> (the caster info's Read): a record with shapes is not modelled.</summary>
        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU32();
            Type = reader.ReadU32();
            Origin = reader.ReadU32();
            Follow = reader.ReadU32();
            Delay = reader.ReadF32();
            MaxTargets = reader.ReadU32();
            Duration = reader.ReadF32();
            StartAngle = reader.ReadF32();
            EndAngle = reader.ReadF32();
            RehitSeconds = reader.ReadF32();
            Radius = reader.ReadF32();
            if (reader.ReadU32() != 0)
                throw new InvalidDataException("ClientExecutedTargeter shapes are not decoded");
        }
    }
}

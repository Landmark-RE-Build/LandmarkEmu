// Ability 0x27 sub 0x18 (C→S): the character controller's contact report (rewrite Phase 4 lane L9; a legacy-form model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AbilityCollisionReport (Abilities 0x27, sub 0x18; C→S, built in the character controller's contact handling
    /// FUN_142dd0960 / FUN_142dd1610): the local character touched other entities (a story prop, a creature) while an
    /// ability that reports collisions was running. {u64 reporter, u32 n + n × u64 entity, u32 n + n × vec4 contact
    /// point}. The server does its own hit checks, so this is read and ignored.
    /// <para>Lenient, as the server always read it: a list whose count runs past the body stops at the last whole element and
    /// sets <see cref="ZoneMessage.Truncated"/>; Write then gives back the counts as read with the elements read.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.CollisionReport, Direction.ToServer)]
    public sealed class AbilityCollisionReport : ZoneMessage
    {
        public ulong Reporter { get; set; }
        public List<ulong> Entities { get; } = new();
        public List<Vector4> Points { get; } = new();

        /// <summary>The two counts as the body gave them (Write uses them when the body was short).</summary>
        private uint entityCount, pointCount;

        public override void Read(GamePacketReader reader)
        {
            Reporter = reader.ReadU64();
            entityCount = reader.ReadU32();
            for (uint i = 0; i < entityCount && reader.BytesRemaining >= 8; i++)
                Entities.Add(reader.ReadU64());
            pointCount = reader.ReadU32();
            for (uint i = 0; i < pointCount && reader.BytesRemaining >= 16; i++)
                Points.Add(new Vector4(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32()));
            Truncated = Entities.Count < entityCount || Points.Count < pointCount;
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Reporter);
            writer.WriteU32(Truncated ? entityCount : (uint)Entities.Count);
            foreach (ulong entity in Entities)
                writer.WriteU64(entity);
            writer.WriteU32(Truncated ? pointCount : (uint)Points.Count);
            foreach (Vector4 point in Points)
            {
                writer.WriteF32(point.X);
                writer.WriteF32(point.Y);
                writer.WriteF32(point.Z);
                writer.WriteF32(point.W);
            }
        }
    }
}

// Ability 0x27 sub 1 (C→S): a cast (rewrite Phase 4 lane L9: moved out of AbilityMessages.cs, given a Write; new form in
// Phase 5 wave D1, once the handler-table golden no longer pinned its legacy line).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The client starting an ability (Abilities sub 1, built in FUN_142d71800, written by FUN_142d626d0). Only the
    /// start is read; the rest (target position, direction, target guid...) is kept raw.
    /// </summary>
    [ZoneMessage(ZoneBase.Ability, AbilitySub.CastAttempt, Direction.ToServer)]
    public sealed class AbilityCastAttempt : ZoneMessage
    {
        public ulong CastGuid { get; set; }
        public uint CastHash { get; set; }
        public uint Sequence { get; set; }
        public uint AbilityId { get; set; }
        public float TargetX { get; set; }
        public float TargetY { get; set; }
        public float TargetZ { get; set; }
        /// <summary>Everything after the target point (normal, target ids…), kept for logging until decoded.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>
        /// Where the tool's targeting ring is (tail bytes 44-55: x, y, z), the spot the player picked. The first
        /// target point is the camera-line hit instead. Null when the tail is too short or empty.
        /// </summary>
        public System.Numerics.Vector3? RingPoint
        {
            get
            {
                if (Tail == null || Tail.Length < 56)
                    return null;
                var p = new System.Numerics.Vector3(BitConverter.ToSingle(Tail, 44), BitConverter.ToSingle(Tail, 48), BitConverter.ToSingle(Tail, 52));
                return p == System.Numerics.Vector3.Zero || float.IsNaN(p.X) ? null : p;
            }
        }

        /// <summary>
        /// The aim ray of a reticle cast (ranged weapons): somewhere in the tail the client puts the camera position (vec3,
        /// then w = 1.0) followed by the unit aim direction (vec3). Found by scanning for that shape near
        /// <paramref name="player"/>; null when the tail has none.
        /// </summary>
        public (System.Numerics.Vector3 Origin, System.Numerics.Vector3 Direction)? AimRay(System.Numerics.Vector3 player)
        {
            if (Tail == null)
                return null;
            for (int k = 0; k + 28 <= Tail.Length; k++)
            {
                if (BitConverter.ToSingle(Tail, k + 12) != 1f)
                    continue;
                var origin = new System.Numerics.Vector3(BitConverter.ToSingle(Tail, k), BitConverter.ToSingle(Tail, k + 4), BitConverter.ToSingle(Tail, k + 8));
                var dir = new System.Numerics.Vector3(BitConverter.ToSingle(Tail, k + 16), BitConverter.ToSingle(Tail, k + 20), BitConverter.ToSingle(Tail, k + 24));
                if (float.IsNaN(origin.X) || float.IsNaN(dir.X) || MathF.Abs(dir.Length() - 1f) > 0.01f)
                    continue;
                if (System.Numerics.Vector3.Distance(origin, player) < 30f)
                    return (origin, dir);
            }
            return null;
        }

        public override void Read(GamePacketReader reader)
        {
            CastGuid = reader.ReadU64();
            CastHash = reader.ReadU32();
            Sequence = reader.ReadU32();
            AbilityId = reader.ReadU32();
            TargetX = reader.ReadF32();
            TargetY = reader.ReadF32();
            TargetZ = reader.ReadF32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(CastGuid);
            writer.WriteU32(CastHash);
            writer.WriteU32(Sequence);
            writer.WriteU32(AbilityId);
            writer.WriteF32(TargetX);
            writer.WriteF32(TargetY);
            writer.WriteF32(TargetZ);
            writer.WriteBytes(Tail);
        }
    }
}

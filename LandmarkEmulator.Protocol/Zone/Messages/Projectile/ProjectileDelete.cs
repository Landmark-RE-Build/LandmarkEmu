// Projectile 0xEE sub 3 (S→C): a projectile ended (rewrite Phase 5 wave D1 lane L9; written by hand in
// Game/Combat/Projectiles.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Delete, ProjectileBase 0xEE sub 3, S→C (reader FUN_14318d320). Layout: <c>{u32 id, vec4 impact point (x, y, z,
    /// w), u32, bool hit, u64 target}</c>: the client plays the impact (FUN_1436d6b60), then its projectile manager drops
    /// the projectile. Sent by Game.Combat.Projectiles.Delete to the players who saw the shot.
    /// </summary>
    [ZoneMessage(ZoneBase.Projectile, ProjectileSub.Delete, Direction.ToClient)]
    public sealed class ProjectileDelete : ZoneMessage
    {
        /// <summary>The projectile id of its Create.</summary>
        public uint Id { get; set; }

        /// <summary>Where it ended (hit or miss), in the local frame.</summary>
        public Vector3 Impact { get; set; }

        /// <summary>The impact point's w (the server always sends 1).</summary>
        public float ImpactW { get; set; } = 1f;

        /// <summary>The u32 after the impact point (the server always sends 0).</summary>
        public uint Unknown0 { get; set; }

        /// <summary>Whether it hit <see cref="Target"/>.</summary>
        public bool Hit { get; set; }

        /// <summary>The entity hit (0 for a miss).</summary>
        public ulong Target { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Id = reader.ReadU32();
            Impact = ProjectileCreate.ReadVector(reader);
            ImpactW = reader.ReadF32();
            Unknown0 = reader.ReadU32();
            Hit = reader.ReadBool();
            Target = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Id);
            ProjectileCreate.WriteVector(writer, Impact);
            writer.WriteF32(ImpactW);
            writer.WriteU32(Unknown0);
            writer.WriteBool(Hit);
            writer.WriteU64(Target);
        }
    }
}

// Projectile 0xEE sub 1 (S→C): a projectile the client draws (rewrite Phase 5 wave D1 lane L9; written by hand in
// Game/Combat/Projectiles.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Create, ProjectileBase 0xEE sub 1, S→C (reader FUN_14318ce10; OPEN-LEADS L138 / L156). Layout: <c>{u32 id, u32
    /// definition, vec3 origin, vec3 course, u64 shooter, bool gravity, f32 range, vec3 aim, f32 turn rate, u64 homing
    /// target, f32 turn fade, vec3 homing point, u64 homing start}</c>. The client files the projectile by its id and
    /// draws it with the ProjectileDefinitions entry's model and trail; nothing else in the client creates one [P]. The
    /// offsets below are the reader's packet fields and where it puts them on the projectile. Sent by
    /// Game.Combat.Projectiles.Create to the players who can see the shot.
    /// </summary>
    [ZoneMessage(ZoneBase.Projectile, ProjectileSub.Create, Direction.ToClient)]
    public sealed class ProjectileCreate : ZoneMessage
    {
        /// <summary>The projectile id (+0x18), the key of the later Delete.</summary>
        public uint Id { get; set; }

        /// <summary>The ProjectileDefinitions id (+0x1c).</summary>
        public uint Definition { get; set; }

        /// <summary>Where the shot starts (+0x20), in the local frame.</summary>
        public Vector3 Origin { get; set; }

        /// <summary>
        /// The course (+0x2c): a unit vector is scaled by the definition's speed (def +0x24, init FUN_143c9fa70); any
        /// other length is used as the velocity.
        /// </summary>
        public Vector3 Course { get; set; }

        /// <summary>
        /// The shooter's guid (+0x38 → projectile +0x20): a definition that names a bone starts the shot there
        /// (FUN_1436d5c40); 0 for none.
        /// </summary>
        public ulong Shooter { get; set; }

        /// <summary>Gravity on (+0x40 → projectile +0x8c); the server always sends false.</summary>
        public bool Gravity { get; set; }

        /// <summary>
        /// The maximum range (+0x48 → +0x48): every frame the base update FUN_143c9fca0 clamps the shot to that distance
        /// from its start and marks it stopped, so 0 pins it at the origin [P].
        /// </summary>
        public float Range { get; set; }

        /// <summary>The aim point (+0x4c → +0x3c) [I]; the only field the reader leaves unread.</summary>
        public Vector3 Aim { get; set; }

        /// <summary>
        /// The homing turn rate (+0x44 → +0xa8; used only while a homing point is set and its start time has passed);
        /// 0: no homing.
        /// </summary>
        public float TurnRate { get; set; }

        /// <summary>The homing target's guid (+0x58); without a turn rate the shot does not home.</summary>
        public ulong HomingTarget { get; set; }

        /// <summary>Seconds for the turn rate to fade to 0 (+0x60).</summary>
        public float TurnFade { get; set; }

        /// <summary>A fixed homing point (+0x64 → +0x9c).</summary>
        public Vector3 HomingPoint { get; set; }

        /// <summary>The homing start time (+0x70 → +0xb8).</summary>
        public ulong HomingStart { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Id = reader.ReadU32();
            Definition = reader.ReadU32();
            Origin = ReadVector(reader);
            Course = ReadVector(reader);
            Shooter = reader.ReadU64();
            Gravity = reader.ReadBool();
            Range = reader.ReadF32();
            Aim = ReadVector(reader);
            TurnRate = reader.ReadF32();
            HomingTarget = reader.ReadU64();
            TurnFade = reader.ReadF32();
            HomingPoint = ReadVector(reader);
            HomingStart = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Id);
            writer.WriteU32(Definition);
            WriteVector(writer, Origin);
            WriteVector(writer, Course);
            writer.WriteU64(Shooter);
            writer.WriteBool(Gravity);
            writer.WriteF32(Range);
            WriteVector(writer, Aim);
            writer.WriteF32(TurnRate);
            writer.WriteU64(HomingTarget);
            writer.WriteF32(TurnFade);
            WriteVector(writer, HomingPoint);
            writer.WriteU64(HomingStart);
        }

        /// <summary>A vec3 as the family writes it: x, y, z as f32.</summary>
        internal static Vector3 ReadVector(GamePacketReader reader)
            => new(reader.ReadF32(), reader.ReadF32(), reader.ReadF32());

        internal static void WriteVector(GamePacketWriter writer, Vector3 v)
        {
            writer.WriteF32(v.X);
            writer.WriteF32(v.Y);
            writer.WriteF32(v.Z);
        }
    }
}

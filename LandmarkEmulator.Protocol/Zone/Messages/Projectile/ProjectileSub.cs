// The sub-opcodes of the Projectile family 0xEE (rewrite Phase 5 wave D1 lane L9; constants of Game/Combat/Projectiles.cs
// before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of ProjectileBase 0xEE (i16 sub, S→C only; reader FUN_14318fbe0, zone dispatcher case 0x73).
    /// Written by hand, next to the family's messages: the client's packet-id tables do not list this family, so
    /// tools/refactor/zone_subs.py generates no <c>Zone/Subs/ProjectileSub.cs</c> (Tests/Packets/ZoneRegistryTests keeps
    /// the generated classes equal to those tables). The numbers are the reader's cases, the ones the server has always
    /// sent.
    /// </summary>
    public static class ProjectileSub
    {
        /// <summary>A new projectile (FUN_14318ce10): <see cref="ProjectileCreate"/>.</summary>
        public const uint Create = 0x1;
        /// <summary>A new course for a projectile (FUN_14318d480): u32 id, vec3, vec3. The server does not send it.</summary>
        public const uint Update = 0x2;
        /// <summary>A projectile ended (FUN_14318d320): <see cref="ProjectileDelete"/>.</summary>
        public const uint Delete = 0x3;
    }
}

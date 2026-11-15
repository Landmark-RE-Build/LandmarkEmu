// The sub-opcodes of the Combat family 0x24 the server reads or sends (rewrite Phase 4 lane L9, the per-family recipe
// in docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of CombatBase 0x24 (u16 sub, both directions) that the server reads or sends. Written by hand, next
    /// to the family's messages: the client's packet-id tables do not list this family, so tools/refactor/zone_subs.py
    /// generates no <c>Zone/Subs/CombatSub.cs</c>. The client's classes are CombatPacketAutoAttackTarget,
    /// CombatPacketAutoAttackOff, CombatPacketSingleAttackTarget, CombatPacketEnableBossDisplay and
    /// CombatPacketLastDamageTime (the numbers the server has always used, numbered as in 0.695).
    /// </summary>
    public static class CombatSub
    {
        public const uint AutoAttackTarget = 0x2;
        public const uint AutoAttackOff = 0x3;
        public const uint SingleAttackTarget = 0x4;
        public const uint EnableBossDisplay = 0xA;
        public const uint LastDamageTime = 0xD;
    }
}

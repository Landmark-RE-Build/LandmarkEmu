// The sub-opcodes of the Target family 0xB5 the server reads or sends (rewrite Phase 4 lane L9, the per-family recipe
// in docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of TargetBase 0xB5 (u16 sub, both directions) that the server reads or sends. Written by hand, next
    /// to the family's messages: the client's packet-id tables do not list this family, so tools/refactor/zone_subs.py
    /// generates no <c>Zone/Subs/TargetSub.cs</c>. The client's classes are TargetPacketRequestSetTarget,
    /// TargetPacketRequestRemoveTarget, TargetPacketRequestRemoveAllTargets, TargetPacketSetTarget and
    /// TargetPacketRemoveTarget (readers 0.695 FUN_143138df0 / FUN_143138d30).
    /// </summary>
    public static class TargetSub
    {
        public const uint RequestSetTarget = 0x2;
        public const uint RequestRemoveTarget = 0x3;
        public const uint RequestRemoveAllTargets = 0x4;
        public const uint SetTarget = 0x6;
        public const uint RemoveTarget = 0x7;
    }
}

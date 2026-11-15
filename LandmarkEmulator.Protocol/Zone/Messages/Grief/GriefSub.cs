// The sub-opcodes of the Grief family 0xC0 the server sends (rewrite Phase 4 lane L9, the per-family recipe in
// docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of GriefBase 0xC0 (u8 sub after the opcode, server to client; dispatcher 0.695 FUN_142ee1bf0,
    /// 0.589 FUN_142e42e60). Written by hand, next to the family's messages: the client reads the family inline and no
    /// packet-id table lists it (tools/refactor/zone_subs.py EXTRA_FAMILIES), so no <c>Zone/Subs/GriefSub.cs</c> is
    /// generated. The names are the client's handlers' (SetGriefPoints, SetGriefLevel, the reset).
    /// </summary>
    public static class GriefSub
    {
        public const uint SetPoints = 0x1;
        public const uint SetLevel = 0x2;
        public const uint Reset = 0x3;
    }
}

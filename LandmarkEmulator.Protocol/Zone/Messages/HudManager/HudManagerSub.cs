// The sub-opcodes of the HudManager family 0xDC (rewrite Phase 4 lane L12; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The subs of HudManagerBase 0xDC (u8 sub), the client's HudPackets. Written by hand, next to the family's messages:
    /// the client's packet-id tables list HudPackets' ids only under ActivityManager 0x8F (Zone/Subs/ActivityManagerSub:
    /// RadialMenuRequest 1, RadialMenuResponse 2, DisplayNotification 3), so tools/refactor/zone_subs.py generates no
    /// <c>Zone/Subs/HudManagerSub.cs</c>. The coverage table has sub 1 (C→S) and sub 2 (S→C) under 0xDC.
    /// </summary>
    public static class HudManagerSub
    {
        public const uint RadialMenuRequest = 0x1;
        public const uint RadialMenuResponse = 0x2;
    }
}

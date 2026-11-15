// The sub-opcodes of the Ui family 0x32 the server reads (rewrite Phase 4 lane L12; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The subs of UiBase 0x32 (u8 sub) the server handles. Written by hand, next to the family's messages: the client's
    /// packet-id tables do not list the family (tools/refactor/zone_subs.py generates no <c>Zone/Subs/UiSub.cs</c>); the
    /// coverage table has sub 0x17 C→S.
    /// </summary>
    public static class UiSub
    {
        public const uint EventTriggered = 0x17;
    }
}

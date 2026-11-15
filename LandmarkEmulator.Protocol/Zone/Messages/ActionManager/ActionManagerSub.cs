// The sub-opcodes of the ActionManager family 0x9A (rewrite Phase 4 lane L5; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of ActionManagerBase 0x9A (u8 sub), the hotbar. Written by hand, next to the family's messages:
    /// the client's packet-id tables do not list this family, so tools/refactor/zone_subs.py generates no
    /// <c>Zone/Subs/ActionManagerSub.cs</c>. The names are the client's classes (ActionManagerPacketRequestClearSlot,
    /// ActionManagerPacketRequestSetSlot, ActionManagerPacketDefaultSlot, ActionManagerPacketDefaultAllSlots and the
    /// S→C ActionManagerPacketUpdateSlot); the numbers are the research trace's coverage table and the ones the server
    /// has always read and sent.
    /// </summary>
    public static class ActionManagerSub
    {
        public const uint RequestClearSlot = 0x1;
        public const uint RequestSetSlot = 0x2;
        public const uint DefaultSlot = 0x3;
        public const uint DefaultAllSlots = 0x4;
        /// <summary>ActionManagerPacketUpdateSlot (S→C, <see cref="ActionManagerUpdateSlot"/>).</summary>
        public const uint UpdateSlot = 0x5;
    }
}

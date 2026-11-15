// ActionManager 0x9A sub 1 (C→S): clear a hotbar slot (rewrite Phase 4 lane L5; the handler read it with BitConverter before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ActionManagerPacketRequestClearSlot, ActionManager 0x9A sub 1, C→S [P: 1× in play]. Layout: <c>{u32 bar, u32 slot}</c>.
    /// Dragging a slot elsewhere sends a set of the new slot, then this clear of the old one.
    /// <list type="bullet">
    ///   <item><see cref="BarId"/>, <see cref="SlotId"/>: the bar and the slot on it.</item>
    /// </list>
    /// Lenient: a body shorter than its fields is not read (<see cref="ZoneMessage.Truncated"/>, every byte in
    /// <see cref="Tail"/>) and the handler counts it unanswered, as the old length check did.
    /// The server empties the slot (Player.SetActionSlot with type 0), saves and confirms it (ActionManagerUpdateSlot).
    /// </summary>
    [ZoneMessage(ZoneBase.ActionManager, ActionManagerSub.RequestClearSlot, Direction.ToServer)]
    public sealed class ActionManagerRequestClearSlot : ZoneMessage
    {
        public uint BarId { get; set; }
        public uint SlotId { get; set; }
        /// <summary>Bytes after the request, which the server never read (kept, so a longer body reads without a warning).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 8)
                Truncated = true;
            else
            {
                BarId = reader.ReadU32();
                SlotId = reader.ReadU32();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(BarId);
                writer.WriteU32(SlotId);
            }
            writer.WriteBytes(Tail);
        }
    }
}

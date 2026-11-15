// ActionManager 0x9A sub 3 (C→S): put one hotbar slot back to its default (rewrite Phase 4 lane L5; the handler read it with BitConverter before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ActionManagerPacketDefaultSlot, ActionManager 0x9A sub 3, C→S (client FUN_14339f280) [P]. Layout:
    /// <c>{u32 bar, u32 slot}</c>. The client has already put the slot back to its ActionSlotDefinitions default; the
    /// server forgets the saved choice, so the default stays after a relog (Player.ForgetActionSlots). Nothing is sent.
    /// <list type="bullet">
    ///   <item><see cref="BarId"/>, <see cref="SlotId"/>: the bar and the slot on it.</item>
    /// </list>
    /// Lenient: a body shorter than its fields is not read (<see cref="ZoneMessage.Truncated"/>, every byte in
    /// <see cref="Tail"/>) and the handler counts it unanswered, as the old length check did.
    /// </summary>
    [ZoneMessage(ZoneBase.ActionManager, ActionManagerSub.DefaultSlot, Direction.ToServer)]
    public sealed class ActionManagerDefaultSlot : ZoneMessage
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

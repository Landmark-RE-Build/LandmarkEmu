// ActionManager 0x9A sub 2 (C→S): set a hotbar slot (rewrite Phase 4 lane L5; the handler read it with BitConverter before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ActionManagerPacketRequestSetSlot, ActionManager 0x9A sub 2, C→S [P: 1× in play]. Layout:
    /// <c>{u32 bar, u32 slot, u32 type, u64 value}</c>, the body of ActionManagerUpdateSlot. Sent for a drag onto the bar
    /// (Lua Ui.SetSlot). A right-clicked bag tool no longer arrives here on 0.695 (the 0.589 client sent this for it;
    /// 0.695 sends an equip, and the server places the tool: ItemTransfers.IsRightClickEquip).
    /// <list type="bullet">
    ///   <item><see cref="BarId"/>, <see cref="SlotId"/>: the bar and the slot on it.</item>
    ///   <item><see cref="Type"/>: 0 empty, 1 item definition id, 2 item guid (in <see cref="Value"/>).</item>
    /// </list>
    /// Lenient: a body shorter than its fields is not read (<see cref="ZoneMessage.Truncated"/>, every byte in
    /// <see cref="Tail"/>) and the handler counts it unanswered, as the old length check did.
    /// The server checks the slot (Player.SetActionSlot: an item slot must name one of the player's own items), saves it
    /// and confirms it with ActionManagerUpdateSlot.
    /// </summary>
    [ZoneMessage(ZoneBase.ActionManager, ActionManagerSub.RequestSetSlot, Direction.ToServer)]
    public sealed class ActionManagerRequestSetSlot : ZoneMessage
    {
        public uint BarId { get; set; }
        public uint SlotId { get; set; }
        public uint Type { get; set; }
        public ulong Value { get; set; }
        /// <summary>Bytes after the request, which the server never read (kept, so a longer body reads without a warning).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 20)
                Truncated = true;
            else
            {
                BarId = reader.ReadU32();
                SlotId = reader.ReadU32();
                Type = reader.ReadU32();
                Value = reader.ReadU64();
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(BarId);
                writer.WriteU32(SlotId);
                writer.WriteU32(Type);
                writer.WriteU64(Value);
            }
            writer.WriteBytes(Tail);
        }
    }
}

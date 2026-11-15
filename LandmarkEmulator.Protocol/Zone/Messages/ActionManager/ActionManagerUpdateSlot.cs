// ActionManager 0x9A sub 0x5 (S→C): one hotbar slot set (rewrite Phase 4 lane L5; a legacy-form model on the ActionManagerUpdateSlotWire opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ActionManagerPacketUpdateSlot, ActionManager 0x9A sub 5, S→C [P]. Layout: <c>{u32 bar, u32 slot, u32 type, u64
    /// value}</c>. Sets one action bar slot: type 1 = an item definition id in <see cref="Value"/> (as
    /// ActionSlotDefinitions.txt), 2 = one of the player's own items (its guid), 0 = empty. Sent by the Player when it
    /// confirms a slot the client asked for (Player.SetActionSlot, through the EnqueueMessage alias).
    /// </summary>
    [ZoneMessage(ZoneBase.ActionManager, ActionManagerSub.UpdateSlot, Direction.ToClient)]
    public sealed class ActionManagerUpdateSlot : ZoneMessage
    {
        /// <summary>The action bar.</summary>
        public uint BarId { get; set; }
        /// <summary>The slot on it.</summary>
        public uint SlotId { get; set; }
        /// <summary>0 = empty, 1 = item definition, 2 = item instance.</summary>
        public uint Type { get; set; }
        /// <summary>The definition id or the item guid (0 for an empty slot).</summary>
        public ulong Value { get; set; }

        public override void Read(GamePacketReader reader)
        {
            BarId = reader.ReadU32();
            SlotId = reader.ReadU32();
            Type = reader.ReadU32();
            Value = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(BarId);
            writer.WriteU32(SlotId);
            writer.WriteU32(Type);
            writer.WriteU64(Value);
        }
    }
}

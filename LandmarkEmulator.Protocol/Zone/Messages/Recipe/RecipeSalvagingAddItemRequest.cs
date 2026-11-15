// Recipe 0x42 sub 0x19 (C→S): put an item into a salvage slot (rewrite Phase 4 lane L5; written by hand in Game/Items/Salvaging before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeSalvagingAddItemRequest, Recipe 0x42 sub 0x19, C→S (Lua SalvagingStationAddItem) [P]. Layout:
    /// <c>{u32 recipe, u32 slot, u64 item guid}</c>. A body too short does not read (the dispatcher drops it with a warning;
    /// before, the system caught the read and logged it at debug level). Answered by <see cref="RecipeSalvagingAddItemResponse"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.SalvagingAddItemRequest, Direction.ToServer)]
    public sealed class RecipeSalvagingAddItemRequest : ZoneMessage
    {
        /// <summary>The salvage recipe.</summary>
        public uint RecipeId { get; set; }
        /// <summary>The salvage slot.</summary>
        public uint Slot { get; set; }
        /// <summary>The bag item.</summary>
        public ulong Guid { get; set; }
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            RecipeId = reader.ReadU32();
            Slot = reader.ReadU32();
            Guid = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(RecipeId);
            writer.WriteU32(Slot);
            writer.WriteU64(Guid);
            writer.WriteBytes(Tail);
        }
    }
}

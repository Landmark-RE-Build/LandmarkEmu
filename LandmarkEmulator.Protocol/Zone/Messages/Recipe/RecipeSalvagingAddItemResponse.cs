// Recipe 0x42 sub 0x1A (S→C): the answer to a salvage add-item request (rewrite Phase 4 lane L5; written by hand in Game/Items/Salvaging before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeSalvagingAddItemResponse, Recipe 0x42 sub 0x1A, S→C (reader 0.589 FUN_142e91a90) [P]. Layout:
    /// <c>{bool ok, u32 recipe, u32 slot, u64 item guid}</c>: the request echoed with whether the item fits.
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.SalvagingAddItemResponse, Direction.ToClient)]
    public sealed class RecipeSalvagingAddItemResponse : ZoneMessage
    {
        /// <summary>The item went into the slot.</summary>
        public bool Ok { get; set; }
        /// <summary>As requested.</summary>
        public uint RecipeId { get; set; }
        /// <summary>As requested.</summary>
        public uint Slot { get; set; }
        /// <summary>As requested.</summary>
        public ulong Guid { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Ok = reader.ReadBool();
            RecipeId = reader.ReadU32();
            Slot = reader.ReadU32();
            Guid = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(Ok);
            writer.WriteU32(RecipeId);
            writer.WriteU32(Slot);
            writer.WriteU64(Guid);
        }
    }
}

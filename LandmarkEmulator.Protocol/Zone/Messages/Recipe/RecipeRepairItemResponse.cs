// Recipe 0x42 sub 0x22 (S→C): the answer to a repair request (rewrite Phase 4 lane L5; written by hand in Game/Items/Durability before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeRepairItemResponsePacket, Recipe 0x42 sub 0x22, S→C (the 0.695 client's reader) [P]. Layout:
    /// <c>{bool ok}</c>.
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.RepairItemResponse, Direction.ToClient)]
    public sealed class RecipeRepairItemResponse : ZoneMessage
    {
        /// <summary>Repaired.</summary>
        public bool Ok { get; set; }

        public override void Read(GamePacketReader reader) => Ok = reader.ReadBool();

        public override void Write(GamePacketWriter writer) => writer.WriteBool(Ok);
    }
}

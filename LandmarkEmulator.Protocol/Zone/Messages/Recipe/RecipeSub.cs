// The sub-opcodes of the Recipe family 0x42 (rewrite Phase 4 lane L5; docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of RecipeBase 0x42 (u32 sub; the client's Crafting packets) the server reads or sends. Written by
    /// hand, next to the family's messages: the client's packet-id tables do not list this family, so
    /// tools/refactor/zone_subs.py generates no <c>Zone/Subs/RecipeSub.cs</c>. The names are the client's classes (the
    /// research trace's family table, without <c>Recipe</c> / <c>Packet</c>). The server's start / cancel / complete answers
    /// (2 / 4 / 5 S→C) are named after the client's packet classes (Crafting::RecipeStartResponsePacket and the others);
    /// their owner rows are lane L5's own (tools/refactor/packet-owners.d/L5.tsv).
    /// </summary>
    public static class RecipeSub
    {
        public const uint StartRequest = 0x1;
        public const uint StartResponse = 0x2;
        public const uint CancelRequest = 0x3;
        public const uint CancelResponse = 0x4;
        public const uint CompleteResponse = 0x5;
        public const uint CraftWindowEnableRequest = 0x6;
        public const uint CraftWindowEnableResponse = 0x7;
        public const uint AddRecipeResponse = 0x8;
        public const uint SalvagingStartRequest = 0x18;
        public const uint SalvagingAddItemRequest = 0x19;
        public const uint SalvagingAddItemResponse = 0x1A;
        public const uint ComponentImageSetIdsRequest = 0x1C;
        public const uint ComponentImageSetIdsResponse = 0x1D;
        public const uint HideRecipeResponse = 0x1F;
        public const uint UnhideRecipeResponse = 0x20;
        public const uint RepairItemRequest = 0x21;
        public const uint RepairItemResponse = 0x22;
        public const uint PlayerOpenCraftingWindow = 0x23;
        public const uint ZoneCraftingWindow = 0x24;
    }
}

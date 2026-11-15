// Recipe 0x42 sub 0x24 (S→C): the server closes or refreshes a station window (rewrite Phase 4 lane L5; written by hand in Game/Production/Crafting before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipePacketZoneCraftingWindow, Recipe 0x42 sub 0x24, S→C (reader 0.695 FUN_142f300e0) [P: 48× in play].
    /// Layout: <c>{u32 station, bool refresh}</c>; false closes the window (the client answers with
    /// <see cref="RecipeCraftWindowEnableRequest"/>; Game/Production/Crafting.CloseWindow).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.ZoneCraftingWindow, Direction.ToClient)]
    public sealed class RecipeZoneCraftingWindow : ZoneMessage
    {
        /// <summary>The crafting station.</summary>
        public uint Station { get; set; }
        /// <summary>False closes the window.</summary>
        public bool Refresh { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Station = reader.ReadU32();
            Refresh = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Station);
            writer.WriteBool(Refresh);
        }
    }
}

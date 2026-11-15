// Recipe 0x42 sub 0x23 (C→S): the client opened a station window itself (rewrite Phase 4 lane L5; written by hand in CraftingHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipePacketPlayerOpenCraftingWindow, Recipe 0x42 sub 0x23, C→S (built by the 0.695 client) [P: 10× in
    /// play]. Layout: <c>{u32 station}</c>. Only UI stations count (55, the Lumen shop); a world station's window is opened by
    /// the server (Game/Production/Crafting.UiStationOpened). A body shorter than the station does not read (the dispatcher
    /// drops it; the old handler threw on it).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.PlayerOpenCraftingWindow, Direction.ToServer)]
    public sealed class RecipePlayerOpenCraftingWindow : ZoneMessage
    {
        /// <summary>The crafting station (CraftingStations.txt).</summary>
        public uint Station { get; set; }
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Station = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Station);
            writer.WriteBytes(Tail);
        }
    }
}

// Recipe 0x42 sub 0x7 (S→C): open a station window (rewrite Phase 4 lane L5; written by hand in Game/Production/CraftingStations before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipeCraftWindowEnableResponsePacket, Recipe 0x42 sub 7, S→C (0.589 reader
    /// FUN_142e91340, and the 0.695 client's) [P: 107× in play]. Layout: <c>{u32 result, u32 station, u64}</c>: result 0 opens the window, 5 is a
    /// private station; the u64 is always 0 from the server (<see cref="Unknown0"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.CraftWindowEnableResponse, Direction.ToClient)]
    public sealed class RecipeCraftWindowEnableResponse : ZoneMessage
    {
        /// <summary>0 = open, 5 = private station.</summary>
        public uint Result { get; set; }
        /// <summary>The crafting station.</summary>
        public uint Station { get; set; }
        /// <summary>Always 0 from the server (not traced yet).</summary>
        public ulong Unknown0 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Result = reader.ReadU32();
            Station = reader.ReadU32();
            Unknown0 = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Result);
            writer.WriteU32(Station);
            writer.WriteU64(Unknown0);
        }
    }
}

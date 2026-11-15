// InstancedGame 0x10D sub 4 (S→C): the game editor's prop list (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGamePropRecipePacket, 0x10D sub 4, S→C [P] (reader 0.589 FUN_143427a10, and the 0.695 client's). Layout:
    /// <c>{u64 game (0 = close the editor), bool enabled, bool complete, u32 n, n × <see cref="InstancedGamePropRecipeItem"/>,
    /// bool open}</c>.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.PropRecipe, Direction.ToClient)]
    public sealed class InstancedGamePropRecipe : ZoneMessage
    {
        public ulong Game { get; set; }
        public bool Enabled { get; set; }
        public bool Complete { get; set; }
        public List<InstancedGamePropRecipeItem> Items { get; set; } = new();
        public bool Open { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Game = reader.ReadU64();
            Enabled = reader.ReadBool();
            Complete = reader.ReadBool();
            Items = reader.ReadRecords<InstancedGamePropRecipeItem>(InstancedGamePropRecipeItem.MinimumSize);
            Open = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Game);
            writer.WriteBool(Enabled);
            writer.WriteBool(Complete);
            writer.WriteRecords(Items);
            writer.WriteBool(Open);
        }
    }
}

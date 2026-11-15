// InstancedGame 0x10D sub 0xE (S→C): the game's settings (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames.Editor.cs until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameGetConfigurationResponsePacket, 0x10D sub 0xE (0.589 0xD), S→C [P] (0.589 FUN_14342b760 / 0.695
    /// FUN_1434dbb20; §B7: settings key u32 = SettingKeyHash, a u32, a string list and the merged rule map). Layout:
    /// <c>{<see cref="InstancedGameConfiguration"/> current, <see cref="InstancedGameConfiguration"/> defaults, u32 n ×
    /// <see cref="InstancedGameTrigger"/>}</c>. The 0.695 client keeps the game's settings (team names, PvPAllowed,
    /// AllowSwitch, joinable teams, victory messages) from it; the editor's settings window shows it.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.GetConfigurationResponse, Direction.ToClient)]
    public sealed class InstancedGameGetConfigurationResponse : ZoneMessage
    {
        public InstancedGameConfiguration Current { get; set; } = new();
        public InstancedGameConfiguration Defaults { get; set; } = new();
        public List<InstancedGameTrigger> Triggers { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Current = reader.ReadRecord<InstancedGameConfiguration>();
            Defaults = reader.ReadRecord<InstancedGameConfiguration>();
            Triggers = reader.ReadRecords<InstancedGameTrigger>(28);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecord(Current);
            writer.WriteRecord(Defaults);
            writer.WriteRecords(Triggers);
        }
    }
}

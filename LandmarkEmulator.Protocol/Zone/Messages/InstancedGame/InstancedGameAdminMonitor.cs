// InstancedGame 0x10D sub 2 (S→C): the admin monitor's site games (rewrite Phase 4 lane L6; written by hand in
// Game/Games/InstancedGames until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameAdminMonitorPacket, 0x10D sub 2, S→C [P] (ClientInstancedGameManager::ProcessPacket 0.589
    /// FUN_14343c3d0 / 0.695 FUN_1434ee920 case 0; reader FUN_143427160 / FUN_1434d6be0). Layout: <c>{u32 n, n ×
    /// <see cref="InstancedGameMonitorLine"/>}</c>, the same bytes in 0.589 and 0.695. The client takes it only if it was
    /// read without error and with no bytes left, and only while page 29 ("Instanced Game Information - Server") is the
    /// current monitor page; it keeps drawing the last one it took. What live put in it is not proven (OPEN-LEADS L81).
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.AdminMonitor, Direction.ToClient)]
    public sealed class InstancedGameAdminMonitor : ZoneMessage
    {
        public List<InstancedGameMonitorLine> Lines { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Lines = reader.ReadRecords<InstancedGameMonitorLine>(InstancedGameMonitorLine.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Lines);
        }
    }
}

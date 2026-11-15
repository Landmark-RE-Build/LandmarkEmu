// ChestBase 0xFF sub 1 (S→C): a chest was clicked (Phase 4 lane L3; written by hand in Game/Fixtures/Chests.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EnableWindow, ChestBase 0xFF sub 1 (u32), S→C (the client's chest dispatcher, 0.589 FUN_142dad120) [P]. Layout:
    /// <c>{u64 chest}</c>. The answer to a click on a chest (Command InteractRequest): the client records the chest and
    /// asks for its contents (<see cref="ChestInventoryListRequest"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Chest, ChestSub.EnableWindow, Direction.ToClient)]
    public sealed class ChestEnableWindow : ZoneMessage
    {
        public ulong Chest { get; set; }

        public override void Read(GamePacketReader reader) => Chest = reader.ReadU64();

        public override void Write(GamePacketWriter writer) => writer.WriteU64(Chest);
    }
}

// ChestBase 0xFF sub 2 (C→S): the chest window closed (Phase 4 lane L3; Game/Fixtures/Chests.cs never read its body).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// StopObservingChest, ChestBase 0xFF sub 2 (u32), C→S [P]: the player closed the chest window, so the server stops
    /// sending them the chest's <see cref="ChestItemAdd"/> / <see cref="ChestItemDelete"/>. The server never read the body
    /// (<see cref="Tail"/>, any length).
    /// </summary>
    [ZoneMessage(ZoneBase.Chest, ChestSub.StopObservingChest, Direction.ToServer)]
    public sealed class ChestStopObservingChest : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

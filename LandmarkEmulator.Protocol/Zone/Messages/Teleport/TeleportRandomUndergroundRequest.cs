// TeleportBase 0xFC sub 0x0B (C->S): Travel, An Underground Adventure (rewrite Phase 4 lane L11; handled in Game/World/Travel.cs's switch
// before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RandomUndergroundRequest, TeleportBase 0xFC sub 0x0B, C→S: Travel → An Underground Adventure. The player goes to a random cavern, on another world of the gateway
    /// when the trip's world roll says so (Game/World/Travel.RandomUnderground, Caves; OPEN-LEADS L131). No body the server reads; whatever follows the sub is
    /// <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Teleport, TeleportSub.RandomUndergroundRequest, Direction.ToServer)]
    public sealed class TeleportRandomUndergroundRequest : ZoneMessage
    {
        /// <summary>Bytes after the sub, never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

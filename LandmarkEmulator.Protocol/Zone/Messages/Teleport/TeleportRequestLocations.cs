// TeleportBase 0xFC sub 2 (C->S): the Travel window's Other Worlds (rewrite Phase 4 lane L11; handled in Game/World/Travel.cs's switch
// before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RequestLocations, TeleportBase 0xFC sub 2, C→S: Travel → Other Worlds, and the client's answer to an ActivateTerminal that does not open the map
    /// (<see cref="TeleportActivateTerminal"/>). Answered with <see cref="TeleportLocations"/> (Game/World/Landscapes.SendLocations). No body the server reads; whatever follows the sub is
    /// <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Teleport, TeleportSub.RequestLocations, Direction.ToServer)]
    public sealed class TeleportRequestLocations : ZoneMessage
    {
        /// <summary>Bytes after the sub, never read by the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

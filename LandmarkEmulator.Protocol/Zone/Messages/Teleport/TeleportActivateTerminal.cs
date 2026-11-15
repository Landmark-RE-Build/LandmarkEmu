// TeleportBase 0xFC sub 1 (S->C): the player stands at a warp node (rewrite Phase 4 lane L11; written by hand in
// Game/World/WarpNetwork.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ActivateTerminal, TeleportBase 0xFC sub 1, S→C (0.695 reader FUN_1430c6a80). Layout: <c>{bool open map, u64
    /// node}</c>: the player is at that node (client warp manager +0x802a0). Open = the Local Travel map straight away;
    /// otherwise the client fires GameEvents:OnPlayerTeleportTerminalInteraction and asks for the travel locations
    /// (<see cref="TeleportRequestLocations"/>), i.e. the Spire menu. The node must be in the network the client holds
    /// (WarpNetwork 0x113 sub 2). Sent when a player uses a portal crystal or the Spire's hub
    /// (Game/World/WarpNetwork.ActivateTerminal).
    /// </summary>
    [ZoneMessage(ZoneBase.Teleport, TeleportSub.ActivateTerminal, Direction.ToClient)]
    public sealed class TeleportActivateTerminal : ZoneMessage
    {
        /// <summary>Open the Local Travel map at once (else the Spire menu).</summary>
        public bool OpenMap { get; set; }
        /// <summary>The node (its entity guid).</summary>
        public ulong Node { get; set; }

        public override void Read(GamePacketReader reader)
        {
            OpenMap = reader.ReadBool();
            Node = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(OpenMap);
            writer.WriteU64(Node);
        }
    }
}

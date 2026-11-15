// Command 0x1E sub 0x4A9 (C→S): the admin monitor's pathing page (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.Monitor.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketPathingDataMonitorUpdateRequest, Command 0x1E sub 0x4A9, C→S [P]: header only, sent every 0.2 s
    /// by the admin monitor's page-32 update FUN_14321c770 (sender FUN_143204600, zone channel). The reply
    /// PathingDataMonitorUpdateResponse 0x4AA has no class or reader in 0.695 (architecture-leads.md L4). Layout:
    /// <c>{tail}</c>.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.PathingDataMonitorUpdateRequest, Direction.ToServer)]
    public sealed class CommandPathingDataMonitorUpdateRequest : ZoneMessage
    {
        /// <summary>The body, as it came (the server only logs it).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

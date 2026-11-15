// Command 0x1E sub 0x3F (C→S): a renderer report (rewrite Phase 5, lane L13; the Command handler's switch passed the body on as bytes).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketRendererDump, Command 0x1E sub 0x3F, C→S [P]. Layout: <c>{tail}</c> (header only in the client): the server records whatever the body holds (Game/Operations/Telemetry.cs, kind "RendererDump"), so the whole body is the <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ReportRendererDump, Direction.ToServer)]
    public sealed class CommandReportRendererDump : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

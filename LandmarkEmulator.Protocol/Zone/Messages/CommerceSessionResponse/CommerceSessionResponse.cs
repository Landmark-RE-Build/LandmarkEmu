// CommerceSessionResponse 0x78 (S→C, no sub): the answer to CommerceSessionRequest 0x77 (rewrite step H4, then Phase 4
// lane L8 the new form; the bytes the world's receive path used to write by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommerceSessionResponse 0x78 {bool ok, string ticket} (reader FUN_142c4f100): the client asked for a session ticket
    /// for a Spice REST payment request (fund wallet, credit cards, redeem code …). The world answers <c>{false, ""}</c>:
    /// the client then fails that request at once ("Failed to request commerce session.") instead of waiting forever.
    /// Never a ticket: nothing is paid with real money here (trace/0695/agent-leads2-d1.md L62). Default: 5 bytes,
    /// <c>00 00 00 00 00</c>. Sent by the telemetry pre-dispatch stage (Network/Handlers/Core/TelemetryHandler).
    /// </summary>
    [ZoneMessage(ZoneBase.CommerceSessionResponse, Direction.ToClient)]
    public sealed class CommerceSessionResponse : ZoneMessage
    {
        public bool Ok { get; set; }
        public string Ticket { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Ok = reader.ReadBool();
            Ticket = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(Ok);
            writer.WriteStr(Ticket);
        }
    }
}

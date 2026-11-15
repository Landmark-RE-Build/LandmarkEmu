// ClientLog 0x6F (C→S, no sub): a line of the client's own log (rewrite Phase 4 lane L12, the per-family recipe in
// docs/packets/recipe.md; the legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketClientLog, family 0x6F without a sub, client → server. Layout <c>{str file, str message}</c>: a log line from
    /// the client, written to the server log at debug level (Network/Handlers/Core/ClientStateHandler); no reply.
    /// <para>Strict, as the server always read it: a body that does not hold both strings throws (the dispatcher drops it
    /// with a warning); bytes after the message are left unread (the dispatcher's trailing-bytes warning).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ClientLog, Direction.ToServer)]
    public sealed class ClientLog : ZoneMessage
    {
        public string File { get; set; } = "";
        public string Message { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            File = reader.ReadStr();
            Message = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(File);
            writer.WriteStr(Message);
        }
    }
}

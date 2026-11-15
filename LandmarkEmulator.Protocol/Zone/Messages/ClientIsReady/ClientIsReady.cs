// ClientIsReady 0x10 (no sub, C→S, empty): SendSelf is loaded (rewrite Phase 5 wave D1, lane L12; a legacy-form model
// on the ClientIsReady opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientIsReady (C→S, empty): SendSelf is loaded; the server sends the rest of the zone (ZoneIn.ClientIsReady).
    /// Bytes after the header are not read (a longer body is a trailing-bytes warning, as before).
    /// </summary>
    [ZoneMessage(ZoneBase.ClientIsReady, Direction.ToServer)]
    public sealed class ClientIsReady : ZoneMessage
    {
        public override void Read(GamePacketReader reader)
        {
        }

        public override void Write(GamePacketWriter writer)
        {
        }
    }
}

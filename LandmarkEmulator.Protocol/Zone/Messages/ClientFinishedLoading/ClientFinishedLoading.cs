// ClientFinishedLoading 0xD (no sub, C→S, empty): the loading screen is gone (rewrite Phase 5 wave D1, lane L12; a
// legacy-form model on the ClientFinishedLoading opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientFinishedLoading (C→S, empty): the loading screen is gone and the world is shown. Bytes after the header are
    /// not read (a longer body is a trailing-bytes warning, as before).
    /// </summary>
    [ZoneMessage(ZoneBase.ClientFinishedLoading, Direction.ToServer)]
    public sealed class ClientFinishedLoading : ZoneMessage
    {
        public override void Read(GamePacketReader reader)
        {
        }

        public override void Write(GamePacketWriter writer)
        {
        }
    }
}

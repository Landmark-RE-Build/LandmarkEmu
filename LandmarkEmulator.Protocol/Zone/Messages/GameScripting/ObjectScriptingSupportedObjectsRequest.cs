// GameScripting 0x111 sub 0x0C (C→S): the props the player may link (rewrite Phase 4 lane L6; Game/Games/StoryTools.Handle
// read nothing of it).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketSupportedObjectsRequest, 0x111 sub 0x0C, C→S [P]. No fields the server reads: any bytes are
    /// <see cref="Tail"/>. Answered with <see cref="ObjectScriptingSupportedObjectsResponse"/> (sub 1).
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.SupportedObjectsRequest, Direction.ToServer)]
    public sealed class ObjectScriptingSupportedObjectsRequest : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

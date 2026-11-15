// TemplateBase 0xF0 sub 1 (C→S): the client asks for its design list (rewrite Phase 4 lane L7; the server read nothing of
// the body, Game/Construction/Templates.cs).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientListRequest, 0xF0 sub 1, C→S [P] (Lua GetList, 0.695 FUN_143069140): sent only while the client has no list
    /// yet (+0xf8) and none asked for (+0xf9). The list is pushed at world entry, so this is the fallback; the server
    /// answers <see cref="TemplateListResponse"/>. The server reads no field: any bytes are <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.ListRequest, Direction.ToServer)]
    public sealed class TemplateListRequest : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();
        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

// TemplateBase 0xF0 sub 0xC (S→C): a design changed (rewrite Phase 4 lane L7; the layout Game/Construction/Templates.cs
// wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UpdateTemplateResponse, 0xF0 sub 0xC, S→C [P]. Layout: <c>{TemplateBasicData}</c>: a design renamed, or gone on or
    /// off the marketplace (it changes category in the Designs window; Game/Construction/Templates.SendUpdated, Rename).
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.UpdateResponse, Direction.ToClient)]
    public sealed class TemplateUpdateResponse : ZoneMessage
    {
        public TemplateBasicData Design { get; set; } = new();

        public override void Read(GamePacketReader reader) => Design = reader.ReadRecord<TemplateBasicData>();
        public override void Write(GamePacketWriter writer) => writer.WriteRecord(Design);
    }
}

// TemplateBase 0xF0 sub 3 (S→C): a design saved or added (rewrite Phase 4 lane L7; the layout
// Game/Construction/Templates.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SaveTemplateResponse, 0xF0 sub 3, S→C [P]. Layout: <c>{bool ok, TemplateBasicData}</c>: the answer to a design
    /// save (the selection request with action 3), and a design added to the list (a Starter Castle piece unlocked, a
    /// prefab from a design item); the client adds it to its Designs list. A refused save carries the name only
    /// (Game/Construction/Templates.Store, SendAdded).
    /// </summary>
    [ZoneMessage(ZoneBase.Template, TemplateSub.SaveResponse, Direction.ToClient)]
    public sealed class TemplateSaveResponse : ZoneMessage
    {
        public bool Ok { get; set; }
        public TemplateBasicData Design { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Ok = reader.ReadBool();
            Design = reader.ReadRecord<TemplateBasicData>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(Ok);
            writer.WriteRecord(Design);
        }
    }
}

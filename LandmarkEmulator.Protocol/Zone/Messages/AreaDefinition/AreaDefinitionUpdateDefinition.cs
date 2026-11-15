// AreaDefinition 0xEA sub 3 (S→C): an area as it now is (rewrite Phase 4 lane L6; the layout
// Game/Games/AreaDefinitions.UpdateBody wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UpdateDefinition, 0xEA sub 3, S→C [P]. Layout: <c>{header, <see cref="AreaDefinitionRecord"/>, bool apply}</c>; the
    /// client's handler (FUN_143d60310) ignores the record unless apply is true, which is what the server sends. Sent to
    /// the landscape's players when an area is made or changed (Game/Games/AreaDefinitions).
    /// </summary>
    [ZoneMessage(ZoneBase.AreaDefinition, AreaDefinitionSub.eAreaDefinitionPacketId_UpdateDefinition, Direction.ToClient)]
    public sealed class AreaDefinitionUpdateDefinition : AreaDefinitionMessage
    {
        public AreaDefinitionRecord Area { get; set; } = new();
        public bool Apply { get; set; } = true;

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            Area = reader.ReadRecord<AreaDefinitionRecord>();
            Apply = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteRecord(Area);
            writer.WriteBool(Apply);
        }
    }
}

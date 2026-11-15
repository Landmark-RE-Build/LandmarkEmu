// AreaDefinition 0xEA sub 4 (C→S): an area whose last shape was removed (rewrite Phase 4 lane L6; it was
// AreaDefinitionRemoveRequest on the legacy opcode).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RemoveDefinition, 0xEA sub 4, C→S [P] (builder FUN_1432fa3f0; Area.Remove of an area's last shape). Layout:
    /// <c>{header, <see cref="AreaDefinitionRecord"/>}</c>; the server reads only its guid. Strict: an unreadable body is
    /// dropped, as before. Answered with RequestResponse (sub 6) by Game/Games/AreaDefinitions.Remove.
    /// </summary>
    [ZoneMessage(ZoneBase.AreaDefinition, AreaDefinitionSub.eAreaDefinitionPacketId_RemoveDefinition, Direction.ToServer)]
    public sealed class AreaDefinitionRemoveDefinitionRequest : AreaDefinitionMessage
    {
        public AreaDefinitionRecord Area { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            Area = reader.ReadRecord<AreaDefinitionRecord>();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteRecord(Area);
        }
    }
}

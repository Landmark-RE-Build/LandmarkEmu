// AreaDefinition 0xEA sub 7 (C→S): the Area Tool's new box (rewrite Phase 4 lane L6; it was
// AreaDefinitionCreateTriggerAreaRequest on the legacy opcode).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CreateTriggerAreaRequest, 0xEA sub 7, C→S [P] (builder FUN_1431a93e0, from the Area Tool FUN_143739100 / Lua
    /// Area.Create). Layout: <c>{header, <see cref="AreaShapeRecord"/>, u32 request}</c>: the box the player drew (type 2,
    /// frame 0, rotation zero) and the client's pending request id, which the answer
    /// (<see cref="AreaDefinitionCreateTriggerAreaResponse"/>, sub 8) must repeat. Strict: an unreadable body is dropped,
    /// as before. Handled by Game/Games/AreaDefinitions.Create.
    /// </summary>
    [ZoneMessage(ZoneBase.AreaDefinition, AreaDefinitionSub.eAreaDefinitionPacketId_CreateTriggerAreaRequest, Direction.ToServer)]
    public sealed class AreaDefinitionCreateTriggerAreaRequest : AreaDefinitionMessage
    {
        public AreaShapeRecord Shape { get; set; } = new();
        public uint RequestId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            Shape = reader.ReadRecord<AreaShapeRecord>();
            RequestId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteRecord(Shape);
            writer.WriteU32(RequestId);
        }
    }
}

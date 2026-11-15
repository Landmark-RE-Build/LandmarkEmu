// AreaDefinition 0xEA sub 2 (C→S): a shape moved between areas (rewrite Phase 4 lane L6; it was
// AreaDefinitionTransferShapeRequest on the legacy opcode).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TransferShape, 0xEA sub 2, C→S [P] (builder FUN_1432fa4c0; Lua Area.Group / Area.Ungroup). Layout: <c>{header,
    /// <see cref="AreaDefinitionRecord"/> to, <see cref="AreaDefinitionRecord"/> from, u64 shape}</c>: area A (gets the
    /// shape), area B (gives it up), the shape's guid. Strict: an unreadable body is dropped, as before. Answered with
    /// RequestResponse (sub 6) by Game/Games/AreaDefinitions.TransferShape.
    /// </summary>
    [ZoneMessage(ZoneBase.AreaDefinition, AreaDefinitionSub.eAreaDefinitionPacketId_TransferShape, Direction.ToServer)]
    public sealed class AreaDefinitionTransferShapeRequest : AreaDefinitionMessage
    {
        public AreaDefinitionRecord To { get; set; } = new();
        public AreaDefinitionRecord From { get; set; } = new();
        public ulong ShapeGuid { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            To = reader.ReadRecord<AreaDefinitionRecord>();
            From = reader.ReadRecord<AreaDefinitionRecord>();
            ShapeGuid = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteRecord(To);
            writer.WriteRecord(From);
            writer.WriteU64(ShapeGuid);
        }
    }
}

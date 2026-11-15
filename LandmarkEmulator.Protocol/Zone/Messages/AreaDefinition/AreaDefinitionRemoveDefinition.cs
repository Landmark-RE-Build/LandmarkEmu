// AreaDefinition 0xEA sub 4 (S→C): an area is gone (rewrite Phase 4 lane L6; the layout
// Game/Games/AreaDefinitions.RemoveBody wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RemoveDefinition, 0xEA sub 4, S→C [P]. Layout: <c>{header, <see cref="AreaDefinitionRecord"/>}</c>: an otherwise
    /// empty record with the area guid (the client's handler FUN_143d5ff40 reads only that; <see cref="Of"/>). Sent to
    /// the landscape's players when an area goes (Game/Games/AreaDefinitions).
    /// </summary>
    [ZoneMessage(ZoneBase.AreaDefinition, AreaDefinitionSub.eAreaDefinitionPacketId_RemoveDefinition, Direction.ToClient)]
    public sealed class AreaDefinitionRemoveDefinition : AreaDefinitionMessage
    {
        public AreaDefinitionRecord Area { get; set; } = new();

        /// <summary>The removal of one area: an empty record carrying its guid.</summary>
        public static AreaDefinitionRemoveDefinition Of(ulong guid) => new() { Area = new AreaDefinitionRecord { Guid = guid } };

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

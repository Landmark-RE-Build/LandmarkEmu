// AreaDefinition 0xEA sub 1 (S→C): every area of the landscape (rewrite Phase 4 lane L6; the layout
// Game/Games/AreaDefinitions.SendAll wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetDefinitions, 0xEA sub 1, S→C [P]. Layout: <c>{header, u32 n × <see cref="AreaDefinitionRecord"/>}</c>. Sent at
    /// login and after every re-zone with the areas of the player's landscape; the client clears its list on it
    /// (FUN_143d5ff60), and zoning clears the "area definitions loaded" flag the loading screen waits on.
    /// </summary>
    [ZoneMessage(ZoneBase.AreaDefinition, AreaDefinitionSub.eAreaDefinitionPacketId_SetDefinitions, Direction.ToClient)]
    public sealed class AreaDefinitionSetDefinitions : AreaDefinitionMessage
    {
        public List<AreaDefinitionRecord> Areas { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            Areas = reader.ReadRecords<AreaDefinitionRecord>();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteRecords(Areas);
        }
    }
}

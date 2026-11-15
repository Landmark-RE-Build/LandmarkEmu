// AreaDefinition 0xEA sub 3 (C→S): a changed area (rewrite Phase 4 lane L6; it was AreaDefinitionUpdateRequest on the
// legacy opcode).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UpdateDefinition, 0xEA sub 3, C→S [P] (builder FUN_1432fa5e0; Lua Area.SetName / AddProperty / RemoveProperty /
    /// SetPropertyValue(s) / Rotate, and Area.Remove of one of several shapes). Layout: <c>{header,
    /// <see cref="AreaDefinitionRecord"/>, bool}</c>: the whole changed area, then a bool (0). Strict for the area; the
    /// closing bool is read only when a byte is left (<see cref="ApplyPresent"/>), as the server always read it. Answered
    /// with RequestResponse (sub 6) by Game/Games/AreaDefinitions.Update.
    /// </summary>
    [ZoneMessage(ZoneBase.AreaDefinition, AreaDefinitionSub.eAreaDefinitionPacketId_UpdateDefinition, Direction.ToServer)]
    public sealed class AreaDefinitionUpdateDefinitionRequest : AreaDefinitionMessage
    {
        public AreaDefinitionRecord Area { get; set; } = new();
        /// <summary>The closing bool (0 from the client; the server never reads its value).</summary>
        public bool Apply { get; set; }
        /// <summary>The body had the closing bool (Write gives it back only then).</summary>
        public bool ApplyPresent { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            Area = reader.ReadRecord<AreaDefinitionRecord>();
            ApplyPresent = reader.BytesRemaining > 0;
            if (ApplyPresent)
                Apply = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteRecord(Area);
            if (ApplyPresent)
                writer.WriteBool(Apply);
        }
    }
}

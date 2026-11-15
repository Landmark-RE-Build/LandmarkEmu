// AreaDefinition 0xEA sub 6 (S→C): the answer to an area request (rewrite Phase 4 lane L6; the layout
// Game/Games/AreaDefinitions.Respond wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RequestResponse, 0xEA sub 6, S→C [P] (reader FUN_1432f8e60). Layout: <c>{header, u64 area, bool success, u32
    /// error}</c>. Clears the client's busy flag that UpdateDefinition, TransferShape and RemoveDefinition set; on failure
    /// error 1 ("...the desired DataSet could not be found on the zone!") and 2 ("We have failed to save your trigger
    /// volume due to invalid values!") show their texts, others nothing (FUN_1432f9c10). The server sends error 0 on
    /// success.
    /// </summary>
    [ZoneMessage(ZoneBase.AreaDefinition, AreaDefinitionSub.eAreaDefinitionPacketId_RequestResponse, Direction.ToClient)]
    public sealed class AreaDefinitionRequestResponse : AreaDefinitionMessage
    {
        public ulong AreaGuid { get; set; }
        public bool Success { get; set; }
        public uint Error { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            AreaGuid = reader.ReadU64();
            Success = reader.ReadBool();
            Error = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteU64(AreaGuid);
            writer.WriteBool(Success);
            writer.WriteU32(Error);
        }
    }
}

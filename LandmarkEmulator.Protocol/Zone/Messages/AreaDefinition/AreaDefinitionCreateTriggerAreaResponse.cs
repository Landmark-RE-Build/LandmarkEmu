// AreaDefinition 0xEA sub 8 (S→C): the answer to the Area Tool (rewrite Phase 4 lane L6; the layout
// Game/Games/AreaDefinitions.RespondCreate wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CreateTriggerAreaResponse, 0xEA sub 8, S→C [P] (reader FUN_1432f78d0, handler FUN_1431b0a70 → the tool's
    /// callback). Layout: <c>{header, bool success, u32 request, u64 area}</c>: the client's pending request id from
    /// <see cref="AreaDefinitionCreateTriggerAreaRequest"/> and the new area's guid (0 on failure).
    /// </summary>
    [ZoneMessage(ZoneBase.AreaDefinition, AreaDefinitionSub.eAreaDefinitionPacketId_CreateTriggerAreaResponse, Direction.ToClient)]
    public sealed class AreaDefinitionCreateTriggerAreaResponse : AreaDefinitionMessage
    {
        public bool Success { get; set; }
        public uint RequestId { get; set; }
        public ulong AreaGuid { get; set; }

        public override void Read(GamePacketReader reader)
        {
            ReadHeader(reader);
            Success = reader.ReadBool();
            RequestId = reader.ReadU32();
            AreaGuid = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            WriteHeader(writer);
            writer.WriteBool(Success);
            writer.WriteU32(RequestId);
            writer.WriteU64(AreaGuid);
        }
    }
}

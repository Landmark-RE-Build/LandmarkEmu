// VoxelConstructionBase 0xF4 sub 7 (S→C): the result of a build request (rewrite Phase 4 lane L7; the layout
// Game/Construction and Game/Terrain wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// VoxelConstructionPacketResponse, 0xF4 sub 7, S→C [P] (0.695 result handler FUN_1430b6560). Layout:
    /// <c>{u32 request type, u32 result, bool}</c>. Result 0 is done; the results with their own client message are
    /// Game/Construction/Building's constants (Failed 1, InsufficientMaterials 0xC, InsufficientProps 0xD,
    /// InsufficientPermissions 0xE, ExceedsTemplateVoxels 0x11, OnlyClaimOwnerTemplateInstances 0x1A); any other
    /// non-zero result shows Construction.GeneralError. The server always sends the bool false [?]
    /// (Building.SendResponse).
    /// </summary>
    [ZoneMessage(ZoneBase.VoxelConstruction, VoxelConstructionSub.Response, Direction.ToClient)]
    public sealed class VoxelConstructionResponse : ZoneMessage
    {
        /// <summary>The request answered (the sub of the client's request, e.g. 1 ApplyDiff, 3 UndoRedo).</summary>
        public uint RequestType { get; set; }
        /// <summary>0 = done, else the failure (see the class summary).</summary>
        public uint Result { get; set; }
        /// <summary>Always false [?].</summary>
        public bool Unknown1 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            RequestType = reader.ReadU32();
            Result = reader.ReadU32();
            Unknown1 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(RequestType);
            writer.WriteU32(Result);
            writer.WriteBool(Unknown1);
        }
    }
}

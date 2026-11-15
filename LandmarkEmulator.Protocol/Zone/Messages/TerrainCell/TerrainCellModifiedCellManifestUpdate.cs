// TerrainCell 0xEC sub 0xB (S→C): one changed cell layer for clients already in the world (rewrite Phase 4 lane L7;
// the layout Game/Terrain/ZoneTerrain.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TerrainCellPacketModifiedCellManifestUpdate, 0xEC sub 0xB (u32 sub), S→C [P] (0.695 reader FUN_14309c1b0).
    /// Layout: <c>{u64 cell, u32 layer code, u32 version, u8 flag}</c>; the code is the layer + 1 for set 0 (1-4 = set 0
    /// layers 0-3, 5-8 = set 1). Tells clients in the world a cell changed so they fetch it
    /// (Game/Terrain/ZoneTerrain.SendManifestEntry).
    /// </summary>
    [ZoneMessage(ZoneBase.TerrainCell, TerrainCellSub.ModifiedCellManifestUpdate, Direction.ToClient)]
    public sealed class TerrainCellModifiedCellManifestUpdate : ZoneMessage
    {
        public ulong CellId { get; set; }
        /// <summary>The layer + 1 for set 0 (1-4), 5-8 for set 1.</summary>
        public uint LayerCode { get; set; }
        public uint Version { get; set; }
        public byte Flag { get; set; }

        public override void Read(GamePacketReader reader)
        {
            CellId = reader.ReadU64();
            LayerCode = reader.ReadU32();
            Version = reader.ReadU32();
            Flag = reader.ReadU8();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(CellId);
            writer.WriteU32(LayerCode);
            writer.WriteU32(Version);
            writer.WriteU8(Flag);
        }
    }
}

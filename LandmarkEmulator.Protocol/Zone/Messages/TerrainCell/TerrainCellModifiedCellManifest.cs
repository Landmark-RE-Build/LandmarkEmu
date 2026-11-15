// TerrainCell 0xEC sub 0xA (S→C): the manifest of the cells the server changed (rewrite Phase 4 lane L7; the body is
// the one the Environment Server builds, carried as bytes).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TerrainCellPacketModifiedCellManifest, 0xEC sub 0xA (u32 sub), S→C [P]: every cell (and layer version) the
    /// server changed on the landscape; the new voxel engine only starts streaming once it has it, then requests those
    /// cells (ClientCellRequest 1). Sent at zone-in (Game/Terrain/ZoneTerrain.SendManifest); the layout is in
    /// docs/terrain.md.
    /// <para>The model carries the body the Environment Server builds (<see cref="Body"/>, the bytes after the u32 sub),
    /// not the decoded list, as the server always sent it (<see cref="OfLegacyBody"/> takes the service's leading high
    /// half of the sub off).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.TerrainCell, TerrainCellSub.ModifiedCellManifest, Direction.ToClient)]
    public sealed class TerrainCellModifiedCellManifest : ZoneMessage
    {
        /// <summary>The manifest's bytes (everything after the u32 sub).</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        /// <summary>The model of a body the Environment Server built with the sub's high half (2 zero bytes) first.</summary>
        public static TerrainCellModifiedCellManifest OfLegacyBody(byte[] legacyBody)
            => new() { Body = TerrainCellBodies.WithoutHighHalf(legacyBody) };

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();
        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}

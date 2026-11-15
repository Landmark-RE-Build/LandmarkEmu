// VoxelConstructionBase 0xF4 sub 0xA (S→C): another player's edit, for its effect (rewrite Phase 4 lane L7; the layout
// Game/Construction and Game/Terrain wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// VoxelConstructionPacketResponseObserved, 0xF4 sub 0xA, S→C [P] (0.695 handler FUN_143166bd0). Layout:
    /// <c>{u32 operation, 8 × f64 box (min x, y, z, 1, max x, y, z, 1; global dm), 3 × u32, bool stamp}</c>. Sent to
    /// the players near an edit so they see its effect: the client maps operation 0-2 to brush 11 FillStamp, or 4 Stamp
    /// when the bool is set (the bool also picks the ShapePlacement vs ShapePlacementNoDestroy effect, FUN_143086570),
    /// 3 → 2 Subtractive, 4 → 1 Heal, 5 → 0 Smoothing, 6 → 5 Paint (ModalToolBrushDefinitions BRUSH_TYPE values).
    /// The three u32 are always 0, 1, 0 [?] (Game/Construction/Building.SendObserved).
    /// </summary>
    [ZoneMessage(ZoneBase.VoxelConstruction, VoxelConstructionSub.ResponseObserved, Direction.ToClient)]
    public sealed class VoxelConstructionResponseObserved : ZoneMessage
    {
        /// <summary>The edit's operation (Building.Observed* constants).</summary>
        public uint Operation { get; set; }
        /// <summary>The box: min x, y, z, 1, max x, y, z, 1 (global dm).</summary>
        public double[] Box { get; set; } = new double[8];
        /// <summary>Always 0, 1, 0 [?].</summary>
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; } = 1;
        public uint Unknown3 { get; set; }
        /// <summary>True for the Stamp placement effect (brush 4), false for the Fill Brush's (brush 11, no-destroy).</summary>
        public bool Stamp { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Operation = reader.ReadU32();
            Box = new double[8];
            for (int i = 0; i < Box.Length; i++)
                Box[i] = reader.ReadF64();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            Unknown3 = reader.ReadU32();
            Stamp = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Operation);
            for (int i = 0; i < 8; i++)
                writer.WriteF64(i < Box.Length ? Box[i] : 0);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteU32(Unknown3);
            writer.WriteBool(Stamp);
        }
    }
}

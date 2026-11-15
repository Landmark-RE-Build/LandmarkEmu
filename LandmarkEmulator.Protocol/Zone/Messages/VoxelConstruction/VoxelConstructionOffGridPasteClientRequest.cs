// VoxelConstructionBase 0xF4 sub 5 (C→S): a paste at a free position and turn (rewrite Phase 4 lane L7; the layout
// Game/Construction/BuildingOffGridPaste.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// OffGridPasteClientRequest, 0xF4 sub 5, C→S [P] (registered "cVoxelConstructionPacketId OffGridPasteClientRequest"
    /// 0x0500F400 next to OffGridPasteZoneRequest 0x1300F400; RTTI vtable 0x144715408). The paste cursor FUN_1436d00b0
    /// sends it instead of the on-grid ClientSelectionAreaRequest when its +0x2e8 flag is set (FUN_1431645b0: constructor
    /// FUN_14315e5a0, copy FUN_14315e3e0; the call slot FUN_14315f270 fills the cell list from the ConstructionArea,
    /// FUN_143161c90, copies the area in, fills the material map and sends it on the Zone channel).
    /// <para>
    /// <b>Body</b> (writer FUN_14315b130; every sub-writer expanded) [P]:
    /// <code>
    /// u8 layer (+0x18, constructor 0xFF)
    /// f64 × 3 position (+0x20; FUN_142da2f20; the cursor's corner as FUN_142e9d500 computes it: cell × cell size +
    ///        voxel × voxel size — global terrain units, the server's TerrainStore.CellOrigin units)
    /// f32 × 16 transform (+0x40..+0x7c; four FUN_142c32fb0 rows, from the clipboard object +0xb0)
    /// u32 paste mode (+0x80, constructor default 1; cursor +0x2e4: 2 Paste Air, 3 Paste Interior Air)
    /// u8 Remove voxels (+0x84; cursor +0x2e0)
    /// u8 × 3 (+0x85; clipboard +0x12c..+0x12e; meaning not found yet)
    /// PropData list (+0x88; FUN_143100870: u32 n × FUN_1430fe1b0, the TemplateCommon::PropData writer)
    /// u64 design guid (+0xa0; clipboard +0x20, 0 for the clipboard — as the on-grid request)
    /// CellIdAndPermanentVersion list (+0xa8; FUN_14315bea0: u32 n × {u64 cell, u32, u32})
    /// material map (+0xc0; FUN_1431005d0: u32 n × {u16 material, i32 voxels})
    /// ConstructionArea (+0xf0): u64 level-2 cell, 3 × u32 voxel origin (+0xf8), 3 × u32 size (+0x104)
    /// u8 (+0x110; clipboard +0x12f; meaning not found yet)
    /// </code>
    /// </para>
    /// <para>
    /// Read with the server's own walk (<see cref="VoxelConstructionBodies"/>): the props and the material map are
    /// stepped over, not decoded (the server places its own copy's props and counts the voxels itself), and kept as sent
    /// in <see cref="PropList"/> and <see cref="MaterialList"/>; more than <see cref="VoxelConstructionBodies.MaxCellsPerEdit"/>
    /// cells or a body that does not end with the last field is refused. A body that does not read is
    /// <see cref="ZoneMessage.Truncated"/>: <see cref="ReadError"/> says why, <see cref="Cells"/> holds the cells read
    /// so far (the server still answers them; their versions are left 0), and every byte is in <see cref="Tail"/>.
    /// </para>
    /// The server resolves the voxels and writes them in one operation (Game/Construction/BuildingOffGridPaste).
    /// </summary>
    [ZoneMessage(ZoneBase.VoxelConstruction, VoxelConstructionSub.OffGridPasteClientRequest, Direction.ToServer)]
    public sealed class VoxelConstructionOffGridPasteClientRequest : ZoneMessage
    {
        /// <summary>The layer (+0x18; the constructor sets 0xFF).</summary>
        public byte Layer { get; set; } = 0xFF;
        /// <summary>The cursor's corner in global terrain units.</summary>
        public double PositionX { get; set; }
        public double PositionY { get; set; }
        public double PositionZ { get; set; }
        /// <summary>The clipboard's 4 × 4 transform, rows first (the fourth row is the translation).</summary>
        public float[] Transform { get; set; } = new float[16];
        /// <summary>Paste mode: 1 the default, 2 Paste Air, 3 Paste Interior Air.</summary>
        public uint PasteMode { get; set; } = 1;
        /// <summary>Remove voxels (paste as delete).</summary>
        public bool RemoveVoxels { get; set; }
        /// <summary>The three bytes after Remove voxels (clipboard +0x12c..+0x12e) [?].</summary>
        public byte Unknown1 { get; set; }
        public byte Unknown2 { get; set; }
        public byte Unknown3 { get; set; }
        /// <summary>The PropData list as sent, its u32 count first (never decoded by the server).</summary>
        public byte[] PropList { get; set; } = new byte[4];
        /// <summary>The design being pasted (0 for the clipboard).</summary>
        public ulong DesignGuid { get; set; }
        /// <summary>Every cell the paste touches (the client holds them pending until each is answered).</summary>
        public List<VoxelConstructionCellIdAndPermanentVersion> Cells { get; set; } = new();
        /// <summary>The client's own material map as sent, its u32 count first (the server counts the voxels itself).</summary>
        public byte[] MaterialList { get; set; } = new byte[4];
        /// <summary>The ConstructionArea: its level-2 cell, voxel origin and size.</summary>
        public ulong AreaCell { get; set; }
        public uint AreaX { get; set; }
        public uint AreaY { get; set; }
        public uint AreaZ { get; set; }
        public uint AreaSizeX { get; set; }
        public uint AreaSizeY { get; set; }
        public uint AreaSizeZ { get; set; }
        /// <summary>The last byte (clipboard +0x12f) [?].</summary>
        public byte Unknown4 { get; set; }

        /// <summary>Why the body did not read (null when it did).</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public string ReadError { get; private set; }
        /// <summary>The whole body when it did not read (or when its lists cannot be kept apart); empty otherwise.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The body read, but a count wrapped the walk round so its lists cannot be kept apart: written back from <see cref="Tail"/>.</summary>
        private bool irregular;

        public override void Read(GamePacketReader reader)
        {
            byte[] body = reader.ReadToEnd();
            try
            {
                Walk(body);
            }
            catch (Exception e)
            {
                ReadError = e.Message;
                Truncated = true;
                Tail = body;
            }
        }

        /// <summary>The server's walk over the body, in its order and at its offsets (it throws where the server threw).</summary>
        private void Walk(byte[] body)
        {
            int p = 1;                                                   // u8 layer
            double x = BitConverter.ToDouble(body, p), y = BitConverter.ToDouble(body, p + 8), z = BitConverter.ToDouble(body, p + 16);
            (PositionX, PositionY, PositionZ) = (x, y, z);
            p += 24;
            var transform = new float[16];
            for (int i = 0; i < 16; i++, p += 4)
                transform[i] = BitConverter.ToSingle(body, p);
            Transform = transform;
            PasteMode = BitConverter.ToUInt32(body, p);
            RemoveVoxels = body[p + 4] != 0;
            int unknownAt = p + 5;
            p += 4 + 1 + 3;
            int propsAt = p;
            uint props = BitConverter.ToUInt32(body, p);
            p += 4;
            for (uint i = 0; i < props; i++)
                p = VoxelConstructionBodies.SkipPropData(body, p);
            int propsEnd = p;
            DesignGuid = BitConverter.ToUInt64(body, p);
            p += 8;
            uint cells = BitConverter.ToUInt32(body, p);
            p += 4;
            if (cells > VoxelConstructionBodies.MaxCellsPerEdit)
                throw new InvalidDataException($"{cells} cells");
            int cellsAt = p;
            for (uint i = 0; i < cells; i++, p += 16)
                Cells.Add(new VoxelConstructionCellIdAndPermanentVersion { Cell = BitConverter.ToUInt64(body, p) });
            int materialsAt = p;
            p += 4 + (int)BitConverter.ToUInt32(body, p) * 6;           // material map (the client's own count)
            int materialsEnd = p;
            AreaCell = BitConverter.ToUInt64(body, p);
            AreaX = BitConverter.ToUInt32(body, p + 8);
            AreaY = BitConverter.ToUInt32(body, p + 12);
            AreaZ = BitConverter.ToUInt32(body, p + 16);
            AreaSizeX = BitConverter.ToUInt32(body, p + 20);
            AreaSizeY = BitConverter.ToUInt32(body, p + 24);
            AreaSizeZ = BitConverter.ToUInt32(body, p + 28);
            p += 32 + 1;
            if (p != body.Length)
                throw new InvalidDataException($"parsed to {p} of {body.Length} bytes");

            // Read: the bytes the walk stepped over, now known to lie inside the body.
            Layer = body[0];
            (Unknown1, Unknown2, Unknown3) = (body[unknownAt], body[unknownAt + 1], body[unknownAt + 2]);
            for (int i = 0; i < Cells.Count; i++)
            {
                Cells[i].Before = BitConverter.ToUInt32(body, cellsAt + i * 16 + 8);
                Cells[i].After = BitConverter.ToUInt32(body, cellsAt + i * 16 + 12);
            }
            Unknown4 = body[p - 1];
            byte[] propList = VoxelConstructionBodies.Slice(body, propsAt, propsEnd);
            byte[] materialList = VoxelConstructionBodies.Slice(body, materialsAt, materialsEnd);
            if (propList == null || materialList == null)
            {
                irregular = true;
                Tail = body;
                return;
            }
            PropList = propList;
            MaterialList = materialList;
        }

        public override void Write(GamePacketWriter writer)
        {
            if (Truncated || irregular)
            {
                writer.WriteBytes(Tail);
                return;
            }
            writer.WriteU8(Layer);
            writer.WriteF64(PositionX);
            writer.WriteF64(PositionY);
            writer.WriteF64(PositionZ);
            for (int i = 0; i < 16; i++)
                writer.WriteF32(Transform[i]);
            writer.WriteU32(PasteMode);
            writer.WriteBool(RemoveVoxels);
            writer.WriteU8(Unknown1);
            writer.WriteU8(Unknown2);
            writer.WriteU8(Unknown3);
            writer.WriteBytes(PropList);
            writer.WriteU64(DesignGuid);
            writer.WriteRecords(Cells);
            writer.WriteBytes(MaterialList);
            writer.WriteU64(AreaCell);
            writer.WriteU32(AreaX);
            writer.WriteU32(AreaY);
            writer.WriteU32(AreaZ);
            writer.WriteU32(AreaSizeX);
            writer.WriteU32(AreaSizeY);
            writer.WriteU32(AreaSizeZ);
            writer.WriteU8(Unknown4);
            writer.WriteBytes(Tail);
        }
    }
}

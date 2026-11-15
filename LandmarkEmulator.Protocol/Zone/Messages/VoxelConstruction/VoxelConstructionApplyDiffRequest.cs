// VoxelConstructionBase 0xF4 sub 1 (C→S): a brush edit, the edited cells as the client drew them (rewrite Phase 4
// lane L7; the layout Game/Construction/Building.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ApplyDiffRequest, 0xF4 sub 1, C→S [P] (VoxelClientImpl → ClientConstructionManager commit, 0.695 FUN_1430aca80;
    /// writer FUN_1430b0510). Sent by every brush (Add, Remove, Smooth, Paint, Fill, Line, Heal, Mesh Shapes).
    /// <para><b>Body</b>:</para>
    /// <code>
    /// u8, 24 bytes                       (Unknown0, Unknown1) [?]
    /// u32 n × cell                       (FUN_1430b1d30 / FUN_1430b0b50; <see cref="TemplateCellEntry"/>): u64 key (the
    ///                                    level-2 cell), u64 cell, u32 type, u32 length + blob, one more u32 for types 2
    ///                                    and 3. The blob is the block codec around an 8000-byte changed-voxel mask and
    ///                                    the edited cell in block format 2; the Heal tool (VoxelEraserCursor) sends the
    ///                                    mask only ("these voxels back to the generated ground").
    /// then the fields after the cell list (decoded 2026-10-13 from live edits):
    /// u64 aimed cell (+0x70), i32 × 3 brush voxel position (+0x78), i32 × 3 brush size (+0x84)
    /// u32 n × (u16 material, i32 count) (+0x90): the client's own material use (its pre-check FUN_1435fd7c0 compares it
    ///                                    with the items held)
    /// u64 build site (+0xc0, FUN_1430b7610)
    /// u32 n × CellIdAndPermanentVersion (+0xc8, FUN_1430b7070): per edited cell the layer-1 version the edit was
    ///                                    based on and the version the client gave the layer after it
    /// u32 operation kind (+0xe0): 1 / 2 box placement without / with an aimed cell, 3 any sculpting brush, 4–9 others
    /// f32 × 3 (+0xe4), u32 n × (u32, vec3, vec3) (+0xf0), u8 (+0x108)   (in <see cref="Tail"/>; the server never read them)
    /// </code>
    /// <para>
    /// Read with the server's own walk (<see cref="VoxelConstructionBodies"/>; same order, same offsets, same
    /// exceptions):
    /// </para>
    /// <list type="bullet">
    ///   <item>the cell count and every cell header must read, else the request is <see cref="ZoneMessage.Truncated"/>:
    ///     <see cref="ReadError"/> says why, <see cref="Cells"/> holds the cells read so far and <see cref="UnfinishedCell"/>
    ///     the key of one whose header broke off (the server answers them all), every byte is in <see cref="Tail"/>;</item>
    ///   <item>a cell whose blob cannot be a packed block (shorter than its 8-byte header, past the body, without the
    ///     A1 B2 C3 D4 magic or with an impossible size) ends the walk: it is the last of <see cref="Cells"/>, its
    ///     <see cref="TemplateCellEntry.Blob"/> the bytes the body has from there and <see cref="BrokenBlobLength"/> the
    ///     length it announced (the server's unpack fails on it as it always did);</item>
    ///   <item>the fields after the cell list are lenient, as the server read them: <see cref="HasAim"/>,
    ///     <see cref="HasVersions"/> (false when the version list or anything before it does not read, or its count is
    ///     out of range) and <see cref="Kind"/> (0 when absent) say how far they got;</item>
    ///   <item><see cref="ClientMaterials"/> is the client's material list when it held 1 to 255 entries (the server
    ///     logs it), else null; the list itself is kept as sent in <see cref="MaterialList"/>.</item>
    /// </list>
    /// A body read only part of the way (or whose counts wrapped the walk round) is written back from <see cref="Tail"/>,
    /// which then holds every byte. The server checks each cell against build permission, charges the material
    /// difference and stores the edit (Game/Construction/Building).
    /// </summary>
    [ZoneMessage(ZoneBase.VoxelConstruction, VoxelConstructionSub.ApplyDiffRequest, Direction.ToServer)]
    public sealed class VoxelConstructionApplyDiffRequest : ZoneMessage
    {
        /// <summary>The first byte [?].</summary>
        public byte Unknown0 { get; set; }
        /// <summary>The 24 bytes after it [?].</summary>
        public byte[] Unknown1 { get; set; } = new byte[24];
        public List<TemplateCellEntry> Cells { get; set; } = new();
        /// <summary>The aimed cell and the brush's voxel position and size.</summary>
        public ulong AimCell { get; set; }
        public int AimX { get; set; }
        public int AimY { get; set; }
        public int AimZ { get; set; }
        public int AimSizeX { get; set; }
        public int AimSizeY { get; set; }
        public int AimSizeZ { get; set; }
        /// <summary>The client's material list as sent, its u32 count first.</summary>
        public byte[] MaterialList { get; set; } = new byte[4];
        /// <summary>The build site (+0xc0).</summary>
        public ulong Site { get; set; }
        /// <summary>Per edited cell: the layer-1 version the edit was based on (Before) and the one after it (After).</summary>
        public List<VoxelConstructionCellIdAndPermanentVersion> Versions { get; set; } = new();
        /// <summary>The operation kind (+0xe0; 0 when the body ends before it).</summary>
        public uint Kind { get; set; }
        /// <summary>The bytes after the operation kind, which the server never read (every byte when the body did not read through it).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>Why the cell list did not read (null when it did).</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public string ReadError { get; private set; }
        /// <summary>The key of a cell whose header broke off (it is not in <see cref="Cells"/>), or null.</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public ulong? UnfinishedCell { get; private set; }
        /// <summary>The length the last cell announced when its blob cannot be a packed block (the walk ended there), or null.</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public int? BrokenBlobLength { get; private set; }
        /// <summary>The aim fields read.</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public bool HasAim { get; private set; } = true;
        /// <summary>The version list read (and everything before it).</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public bool HasVersions { get; private set; } = true;
        /// <summary>The client's material list when it held 1 to 255 entries that all read (the server logs it), else null.</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public List<(ushort Material, int Count)> ClientMaterials { get; private set; }

        /// <summary>The body did not read through the operation kind (or its lists cannot be kept apart): written back from <see cref="Tail"/>.</summary>
        private bool irregular;

        public override void Read(GamePacketReader reader)
        {
            byte[] body = reader.ReadToEnd();
            int p;
            try
            {
                p = WalkCells(body);
            }
            catch (Exception e)
            {
                ReadError = e.Message;
                Truncated = true;
                Tail = body;
                return;
            }
            if (BrokenBlobLength != null)
            {
                HasAim = HasVersions = false;
                irregular = true;
                Tail = body;
                return;
            }
            int end = WalkTrailer(body, p);
            if (end < 0)
            {
                irregular = true;
                Tail = body;
                return;
            }
            Unknown0 = body[0];
            Unknown1 = body[1..25];
            Tail = body[end..];
        }

        /// <summary>The cell list, as the server walked it; the position after it. Stops at a blob that cannot unpack.</summary>
        private int WalkCells(byte[] body)
        {
            int p = 1 + 24;
            int count = BitConverter.ToInt32(body, p);
            p += 4;
            if (count < 0 || count > VoxelConstructionBodies.MaxCellsPerEdit)
                throw new InvalidDataException($"{count} cells");
            for (int n = 0; n < count; n++)
            {
                ulong id = BitConverter.ToUInt64(body, p);
                UnfinishedCell = id;
                uint type = BitConverter.ToUInt32(body, p + 16);
                int length = BitConverter.ToInt32(body, p + 20);
                UnfinishedCell = null;
                var entry = new TemplateCellEntry { Cell = id, Type = type };
                Cells.Add(entry);
                p += 24;
                if (!VoxelConstructionBodies.CouldBePacked(body, p, length))
                {
                    entry.Blob = body[p..];
                    BrokenBlobLength = length;
                    return p;
                }
                entry.Blob = body[p..(p + length)];
                p += length;
                if (type - 2u < 2u)
                    p += 4;
            }
            return p;
        }

        /// <summary>
        /// The fields after the cell list, leniently as the server read them; the position after the operation kind, or
        /// -1 when the body does not read that far (or a count wrapped round).
        /// </summary>
        private int WalkTrailer(byte[] body, int p)
        {
            HasAim = HasVersions = false;
            int cellsEnd = p;
            try
            {
                AimCell = BitConverter.ToUInt64(body, p);
                int bx = BitConverter.ToInt32(body, p + 8), by = BitConverter.ToInt32(body, p + 12), bz = BitConverter.ToInt32(body, p + 16);
                int sx = BitConverter.ToInt32(body, p + 20), sy = BitConverter.ToInt32(body, p + 24), sz = BitConverter.ToInt32(body, p + 28);
                (AimX, AimY, AimZ, AimSizeX, AimSizeY, AimSizeZ) = (bx, by, bz, sx, sy, sz);
                HasAim = true;
                p += 8 + 12 + 12;
                int materialsAt = p;
                int materials = BitConverter.ToInt32(body, p);
                if (materials > 0 && materials < 256)
                {
                    var counts = new List<(ushort, int)>();
                    for (int m = 0; m < materials; m++)
                        counts.Add((BitConverter.ToUInt16(body, p + 4 + m * 6), BitConverter.ToInt32(body, p + 6 + m * 6)));
                    ClientMaterials = counts;
                }
                p += 4 + materials * 6;
                int materialsEnd = p;
                p += 8;
                int n = BitConverter.ToInt32(body, p);
                p += 4;
                if (n < 0 || n > VoxelConstructionBodies.MaxCellsPerEdit)
                    return -1;
                var versions = new List<VoxelConstructionCellIdAndPermanentVersion>();
                for (int i = 0; i < n; i++, p += 16)
                    versions.Add(new VoxelConstructionCellIdAndPermanentVersion
                    {
                        Cell = BitConverter.ToUInt64(body, p), Before = BitConverter.ToUInt32(body, p + 8), After = BitConverter.ToUInt32(body, p + 12),
                    });
                Versions = versions;
                HasVersions = true;
                if (p + 4 > body.Length)
                    return -1;
                Kind = BitConverter.ToUInt32(body, p);

                // Read through the kind: the bytes the walk stepped over, if its positions make slices.
                byte[] materialList = VoxelConstructionBodies.Slice(body, materialsAt, materialsEnd);
                if (materialList == null)
                    return -1;
                MaterialList = materialList;
                Site = BitConverter.ToUInt64(body, materialsEnd);
                for (int c = 0, q = 29; c < Cells.Count; c++)
                {
                    q += 24 + Cells[c].Blob.Length;
                    if (Cells[c].Type - 2u < 2u)
                    {
                        if (q + 4 > cellsEnd)
                            return -1;
                        Cells[c].Extra = BitConverter.ToUInt32(body, q);
                        q += 4;
                    }
                }
                for (int c = 0, q = 29; c < Cells.Count; c++)
                {
                    Cells[c].Cell2 = BitConverter.ToUInt64(body, q + 8);
                    q += 24 + Cells[c].Blob.Length + (Cells[c].Type - 2u < 2u ? 4 : 0);
                }
                return p + 4;
            }
            catch (ArgumentException)
            {
                return -1;
            }
        }

        public override void Write(GamePacketWriter writer)
        {
            if (Truncated || irregular)
            {
                writer.WriteBytes(Tail);
                return;
            }
            writer.WriteU8(Unknown0);
            writer.WriteBytes(Unknown1);
            writer.WriteRecords(Cells);
            writer.WriteU64(AimCell);
            writer.WriteI32(AimX);
            writer.WriteI32(AimY);
            writer.WriteI32(AimZ);
            writer.WriteI32(AimSizeX);
            writer.WriteI32(AimSizeY);
            writer.WriteI32(AimSizeZ);
            writer.WriteBytes(MaterialList);
            writer.WriteU64(Site);
            writer.WriteRecords(Versions);
            writer.WriteU32(Kind);
            writer.WriteBytes(Tail);
        }
    }
}

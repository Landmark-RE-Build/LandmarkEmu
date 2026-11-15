// VoxelConstructionBase 0xF4 sub 2 (C→S): the Selection tool's copy, cut, delete, design save and the paste (rewrite
// Phase 4 lane L7; the layout Game/Construction/BuildingClipboard.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ClientSelectionAreaRequest, 0xF4 sub 2, C→S [P] (writer FUN_14315ae20; the paste writer FUN_1430b96a0; Lua
    /// <c>VoxelClipboard</c> Copy / Cut / Delete, the design save and the paste cursor, FUN_14315e0a0's four callers).
    /// <para><b>Body</b>:</para>
    /// <code>
    /// u8 layer (0xFF)
    /// u32 action                         0 copy, 1 cut, 2 delete key, 3 save design, 4 paste / place design
    /// u64 level-2 cell, u32 × 3 origin (voxels in that cell), u32 × 3 size
    /// u32 n × TemplateCommon::PropData   (the client sends none; kept as sent in PropList)
    /// i32 × 16 rotation                  (4 × 4, rows first)
    /// u32 n × (u16 material, u32 voxels) (the client's own count; kept as sent in MaterialList)
    /// u64 design guid                    (clipboard +0x20: the design being pasted, 0 for the clipboard)
    /// str name                           (a design save's name)
    /// u64 claim guid
    /// u32 n × CellIdAndPermanentVersion  (every cell the box touches, one voxel of margin)
    /// u32 n × block                      (<see cref="TemplateCellEntry"/>: u64 key, u64, u32 type, u32 length, packed
    ///                                    block, one more u32 for types 2 and 3; kept as sent in BlockList)
    /// u32 paste mode                     (request +0x148, default 1; the paste cursor's +0x2c8: 2 Paste Air, 3 Paste
    ///                                    Interior Air, 1 with Remove voxels)
    /// u8 Remove voxels                   (+0x14c, the cursor's +0x2c4: "Paste as Delete")
    /// str tags                           (a design save's tags)
    /// u8                                 [?]
    /// </code>
    /// <para>
    /// A Cut or Delete has already erased the box in the client's own layer 1 and marked its cells pending (a Delete
    /// carries no blocks); a Copy or design save carries the box's voxels as blocks (one 40³ grid per cell of the box,
    /// keyed by the cell's place counted from the box's corner); a paste carries none (the server places its own copy).
    /// </para>
    /// <para>
    /// Read with the server's own walk (<see cref="VoxelConstructionBodies"/>; same order, same offsets, same
    /// exceptions). The listed cells must fit in the body; more than <see cref="VoxelConstructionBodies.MaxCellsPerEdit"/>
    /// are read and then refused; the body must end with the last byte. A body that does not read is
    /// <see cref="ZoneMessage.Truncated"/>: <see cref="ReadError"/> says why, the fields read so far keep their values
    /// (the action, the box, the cells: the server still answers the cells and takes a Cut or Delete back), and every byte
    /// is in <see cref="Tail"/>. A block whose blob cannot be a packed block ends the walk as the last of
    /// <see cref="Blocks"/> with <see cref="BrokenBlobLength"/> (the server's unpack fails on it as it always did).
    /// </para>
    /// </summary>
    [ZoneMessage(ZoneBase.VoxelConstruction, VoxelConstructionSub.ClientSelectionAreaRequest, Direction.ToServer)]
    public sealed class VoxelConstructionClientSelectionAreaRequest : ZoneMessage
    {
        /// <summary>The actions the client sends.</summary>
        public const uint Copy = 0, Cut = 1, Delete = 2, SaveDesign = 3, Paste = 4;

        public byte Layer { get; set; } = 0xFF;
        public uint Action { get; set; }
        /// <summary>The box: its level-2 cell, its origin in voxels of that cell and its size in voxels.</summary>
        public ulong Cell { get; set; }
        public uint X { get; set; }
        public uint Y { get; set; }
        public uint Z { get; set; }
        public uint SizeX { get; set; }
        public uint SizeY { get; set; }
        public uint SizeZ { get; set; }
        /// <summary>The PropData list as sent, its u32 count first (never decoded by the server).</summary>
        public byte[] PropList { get; set; } = new byte[4];
        /// <summary>The 4 × 4 rotation, rows first.</summary>
        public int[] Rotation { get; set; } = new int[16];
        /// <summary>The client's material map as sent, its u32 count first (the server counts the voxels itself).</summary>
        public byte[] MaterialList { get; set; } = new byte[4];
        public ulong DesignGuid { get; set; }
        public string Name { get; set; } = "";
        public ulong ClaimGuid { get; set; }
        public List<VoxelConstructionCellIdAndPermanentVersion> Cells { get; set; } = new();
        /// <summary>The block list as sent, its u32 count first (what a design save stores and the ClipboardData sends back).</summary>
        public byte[] BlockList { get; set; } = new byte[4];
        public uint PasteMode { get; set; } = 1;
        public bool RemoveVoxels { get; set; }
        public string Tags { get; set; } = "";
        /// <summary>The last byte [?].</summary>
        public byte Unknown0 { get; set; }
        /// <summary>Every byte when the body did not read (or its lists cannot be kept apart); empty otherwise.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The blocks of <see cref="BlockList"/> as the walk read them (set by <see cref="Read"/>; not written).</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public List<TemplateCellEntry> Blocks { get; private set; } = new();
        /// <summary>Why the body did not read (null when it did).</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public string ReadError { get; private set; }
        /// <summary>The length the last block announced when its blob cannot be a packed block (the walk ended there), or null.</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public int? BrokenBlobLength { get; private set; }

        /// <summary>The body was not read to its end, or a count wrapped the walk round: written back from <see cref="Tail"/>.</summary>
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
            Action = BitConverter.ToUInt32(body, 1);
            Cell = BitConverter.ToUInt64(body, 5);
            int p = 13;
            X = BitConverter.ToUInt32(body, p);
            Y = BitConverter.ToUInt32(body, p + 4);
            Z = BitConverter.ToUInt32(body, p + 8);
            SizeX = BitConverter.ToUInt32(body, p + 12);
            SizeY = BitConverter.ToUInt32(body, p + 16);
            SizeZ = BitConverter.ToUInt32(body, p + 20);
            p += 24;
            int propsAt = p;
            uint props = BitConverter.ToUInt32(body, p);
            p += 4;
            for (uint i = 0; i < props; i++)
                p = VoxelConstructionBodies.SkipPropData(body, p);
            int propsEnd = p;
            var rotation = new int[16];
            for (int i = 0; i < 16; i++)
                rotation[i] = BitConverter.ToInt32(body, p + i * 4);
            Rotation = rotation;
            p += 64;
            int materialsAt = p;
            p += 4 + (int)BitConverter.ToUInt32(body, p) * 6;   // material map (the client's own; the server counts)
            int materialsEnd = p;
            DesignGuid = BitConverter.ToUInt64(body, p);
            p += 8;
            Name = ReadString(body, ref p);
            int claimAt = p;
            p += 8;
            uint cellCount = BitConverter.ToUInt32(body, p);
            p += 4;
            if ((long)cellCount * 16 > body.Length - p)
                throw new InvalidDataException($"{cellCount} cells");
            for (uint i = 0; i < cellCount; i++, p += 16)
                Cells.Add(new VoxelConstructionCellIdAndPermanentVersion
                {
                    Cell = BitConverter.ToUInt64(body, p), Before = BitConverter.ToUInt32(body, p + 8), After = BitConverter.ToUInt32(body, p + 12),
                });
            // Read first, refused after: the cells are pending on the client until each is answered (else ~50 s).
            if (cellCount > VoxelConstructionBodies.MaxCellsPerEdit)
                throw new InvalidDataException($"{cellCount} cells");
            int blocksAt = p;
            uint blocks = BitConverter.ToUInt32(body, p);
            p += 4;
            for (uint i = 0; i < blocks; i++)
            {
                ulong key = BitConverter.ToUInt64(body, p);
                int cell2At = p + 8;
                p += 16;
                uint type = BitConverter.ToUInt32(body, p);
                int length = (int)BitConverter.ToUInt32(body, p + 4);
                p += 8;
                // The second u64 only now, as the server never read it: the type and length after it did read.
                var entry = new TemplateCellEntry { Cell = key, Cell2 = BitConverter.ToUInt64(body, cell2At), Type = type };
                Blocks.Add(entry);
                if (!VoxelConstructionBodies.CouldBePacked(body, p, length))
                {
                    entry.Blob = body[p..];
                    BrokenBlobLength = length;
                    irregular = true;
                    Tail = body;
                    return;
                }
                entry.Blob = body[p..(p + length)];
                p += length;
                if (type - 2 < 2)
                    p += 4;
            }
            int blocksEnd = p;
            PasteMode = BitConverter.ToUInt32(body, p);
            RemoveVoxels = body[p + 4] != 0;
            p += 4 + 1;
            Tags = ReadString(body, ref p);
            p += 1;
            if (p != body.Length)
                throw new InvalidDataException($"parsed to {p} of {body.Length} bytes");

            // Read: the bytes the walk stepped over, now known to lie inside the body.
            Layer = body[0];
            ClaimGuid = BitConverter.ToUInt64(body, claimAt);
            Unknown0 = body[p - 1];
            byte[] propList = VoxelConstructionBodies.Slice(body, propsAt, propsEnd);
            byte[] materialList = VoxelConstructionBodies.Slice(body, materialsAt, materialsEnd);
            // Every blob lies inside the body (CouldBePacked), so the block list always makes a slice.
            BlockList = body[blocksAt..blocksEnd];
            if (propList == null || materialList == null)
            {
                irregular = true;
                Tail = body;
                return;
            }
            for (int b = 0, q = blocksAt + 4; b < Blocks.Count; b++)
            {
                q += 24 + Blocks[b].Blob.Length;
                if (Blocks[b].Type - 2 < 2)
                {
                    Blocks[b].Extra = BitConverter.ToUInt32(body, q);
                    q += 4;
                }
            }
            PropList = propList;
            MaterialList = materialList;
        }

        /// <summary>A string {u32 length, UTF-8} as the server read it.</summary>
        private static string ReadString(byte[] body, ref int p)
        {
            int length = (int)BitConverter.ToUInt32(body, p);
            string text = System.Text.Encoding.UTF8.GetString(body, p + 4, length);
            p += 4 + length;
            return text;
        }

        public override void Write(GamePacketWriter writer)
        {
            if (Truncated || irregular)
            {
                writer.WriteBytes(Tail);
                return;
            }
            writer.WriteU8(Layer);
            writer.WriteU32(Action);
            writer.WriteU64(Cell);
            writer.WriteU32(X);
            writer.WriteU32(Y);
            writer.WriteU32(Z);
            writer.WriteU32(SizeX);
            writer.WriteU32(SizeY);
            writer.WriteU32(SizeZ);
            writer.WriteBytes(PropList);
            for (int i = 0; i < 16; i++)
                writer.WriteI32(Rotation[i]);
            writer.WriteBytes(MaterialList);
            writer.WriteU64(DesignGuid);
            writer.WriteStr(Name);
            writer.WriteU64(ClaimGuid);
            writer.WriteRecords(Cells);
            writer.WriteBytes(BlockList);
            writer.WriteU32(PasteMode);
            writer.WriteBool(RemoveVoxels);
            writer.WriteStr(Tags);
            writer.WriteU8(Unknown0);
            writer.WriteBytes(Tail);
        }
    }
}

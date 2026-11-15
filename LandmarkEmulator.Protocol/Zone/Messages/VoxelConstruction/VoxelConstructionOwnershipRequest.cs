// VoxelConstructionBase 0xF4 sub 4 (C→S): Voxel Vision asks who built in a site's cells (rewrite Phase 4 lane L7;
// the layout Game/Terrain/ZoneTerrain.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// VoxelConstructionPacketClientOwnershipRequest ("OwnershipRequest" in the 0.695 id table), 0xF4 sub 4, C→S [P].
    /// Layout: <c>{u32 n × (u64 cell, u32 cached version)}</c> (<see cref="VoxelConstructionCellVersion"/>; built in
    /// FUN_143086450 from Lua <c>VoxelOwnership.RequestAllCellsForClaim</c>, FUN_14354c980, which works out the site's
    /// level-2 cells itself: a 210 × 180 × 210 m site lists about 2,550). Every listed cell must be answered before the
    /// request completes (FUN_143083510): <see cref="VoxelConstructionOwnershipUpToDateResponse"/> (0x16) when the
    /// cached version is current, else <see cref="VoxelConstructionOwnershipDataResponse"/> (0x17)
    /// (Game/Terrain/ZoneTerrain, the Voxel Vision answer).
    /// <para>Lenient, as the server read it, and read with the same calls so a short body fails the same way:</para>
    /// <list type="bullet">
    ///   <item>a body under 4 bytes has no count: <see cref="HasCount"/> false, <see cref="ZoneMessage.Truncated"/> set,
    ///     every byte in <see cref="Tail"/> (the server drops it without a word);</item>
    ///   <item>a count below 0, above <see cref="MaxCells"/> or larger than the body holds: <see cref="AnnouncedCount"/>
    ///     says what was announced, <see cref="ZoneMessage.Truncated"/> set, every byte in <see cref="Tail"/> (the server
    ///     logs it and drops it);</item>
    ///   <item>bytes after the listed cells are <see cref="Tail"/>, which the server never read.</item>
    /// </list>
    /// </summary>
    [ZoneMessage(ZoneBase.VoxelConstruction, VoxelConstructionSub.OwnershipRequest, Direction.ToServer)]
    public sealed class VoxelConstructionOwnershipRequest : ZoneMessage
    {
        /// <summary>The most cells one request may list (the server's own cap; ~8 times the largest site's cells).</summary>
        public const int MaxCells = 20000;

        public List<VoxelConstructionCellVersion> Cells { get; set; } = new();
        /// <summary>The body held the 4-byte count (false: nothing was read).</summary>
        public bool HasCount { get; private set; } = true;
        /// <summary>The count the client announced (set by <see cref="Read"/>).</summary>
        public int AnnouncedCount { get; private set; }
        /// <summary>Bytes after the cells (the whole body when the count did not read or did not fit).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            byte[] body = reader.ReadToEnd();
            int n;
            try
            {
                // BitConverter as the server read it: a body of 0 to 3 bytes throws the same ArgumentException.
                n = BitConverter.ToInt32(body, 0);
            }
            catch (ArgumentException)
            {
                HasCount = false;
                Truncated = true;
                Tail = body;
                return;
            }
            AnnouncedCount = n;
            if (n < 0 || n > MaxCells || 4 + n * 12 > body.Length)
            {
                Truncated = true;
                Tail = body;
                return;
            }
            var cells = new List<VoxelConstructionCellVersion>(n);
            for (int i = 0, p = 4; i < n; i++, p += 12)
                cells.Add(new VoxelConstructionCellVersion { Cell = BitConverter.ToUInt64(body, p), Version = BitConverter.ToUInt32(body, p + 8) });
            Cells = cells;
            Tail = body[(4 + n * 12)..];
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
                writer.WriteRecords(Cells);
            writer.WriteBytes(Tail);
        }
    }
}

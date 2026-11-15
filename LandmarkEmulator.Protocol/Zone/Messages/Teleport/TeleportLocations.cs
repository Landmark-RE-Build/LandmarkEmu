// TeleportBase 0xFC sub 3 (S->C): the Travel window's worlds and landscapes (rewrite Phase 4 lane L11; written by hand
// in Game/World/Landscapes.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Locations, TeleportBase 0xFC sub 3, S→C (0.695 reader FUN_1430c4150), the answer to
    /// <see cref="TeleportRequestLocations"/>. Layout: <c>{u32 n, n × world location (FUN_1430c2ad0), u32 k, k × build
    /// site entry (FUN_143007a30)}</c>. The server lists its world with its landscapes, each other world of the gateway
    /// with the same landscapes, and the Events world while an event island is open; never a build site
    /// (Game/World/Landscapes.SendLocations).
    /// </summary>
    [ZoneMessage(ZoneBase.Teleport, TeleportSub.Locations, Direction.ToClient)]
    public sealed class TeleportLocations : ZoneMessage
    {
        public List<TeleportWorldLocation> Worlds { get; set; } = new();
        /// <summary>
        /// The build site list's count. The server sends none; the entry's layout (FUN_143007a30) is not decoded, so only
        /// the count is kept [?: the entries].
        /// </summary>
        public uint BuildSites { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Worlds = reader.ReadRecords<TeleportWorldLocation>(TeleportWorldLocation.MinimumSize);
            BuildSites = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecords(Worlds);
            writer.WriteU32(BuildSites);
        }
    }

    /// <summary>
    /// One world location of <see cref="TeleportLocations"/> (FUN_1430c2ad0). Layout: <c>{u32 world, u32 name text, u32
    /// capacity %, u32 n, n × landscape}</c>.
    /// </summary>
    public sealed class TeleportWorldLocation : IZoneRecord
    {
        /// <summary>World, name, capacity and the landscape count.</summary>
        public const uint MinimumSize = 16;

        /// <summary>The world's id as the client knows it.</summary>
        public uint World { get; set; }
        /// <summary>The world's name text.</summary>
        public uint NameText { get; set; }
        /// <summary>Capacity in percent (the server sends 20: Low).</summary>
        public uint Capacity { get; set; }
        public List<TeleportLandscape> Landscapes { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            World = reader.ReadU32();
            NameText = reader.ReadU32();
            Capacity = reader.ReadU32();
            Landscapes = reader.ReadRecords<TeleportLandscape>(TeleportLandscape.MinimumSize);
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(World);
            writer.WriteU32(NameText);
            writer.WriteU32(Capacity);
            writer.WriteRecords(Landscapes);
        }
    }

    /// <summary>
    /// One landscape of a <see cref="TeleportWorldLocation"/>. Layout: <c>{u32 zone, u32 name text, u32 biome type, u32
    /// build sites, f32 capacity fraction, u32 surface tier, u32 image}</c>.
    /// </summary>
    public sealed class TeleportLandscape : IZoneRecord
    {
        /// <summary>Seven 4-byte fields.</summary>
        public const uint MinimumSize = 28;

        /// <summary>The landscape (zone id).</summary>
        public uint Zone { get; set; }
        /// <summary>Its name text.</summary>
        public uint NameText { get; set; }
        /// <summary>Biome type (0: shown under every filter of the window).</summary>
        public uint Biome { get; set; }
        /// <summary>How many build sites it has.</summary>
        public uint Sites { get; set; }
        /// <summary>Capacity fraction (the server sends 0.2).</summary>
        public float CapacityFraction { get; set; }
        /// <summary>Surface tier (the server sends 1).</summary>
        public uint Tier { get; set; }
        /// <summary>
        /// The row's image, an Images.txt id (drawn through the zone row's ImageId, FUN_143174ca0): 10228 is
        /// back_depthSelector_tier1.dds, the tier-1 image (trace/0695/agent-leads3-b.md L14).
        /// </summary>
        public uint Image { get; set; }

        public void Read(GamePacketReader reader)
        {
            Zone = reader.ReadU32();
            NameText = reader.ReadU32();
            Biome = reader.ReadU32();
            Sites = reader.ReadU32();
            CapacityFraction = reader.ReadF32();
            Tier = reader.ReadU32();
            Image = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Zone);
            writer.WriteU32(NameText);
            writer.WriteU32(Biome);
            writer.WriteU32(Sites);
            writer.WriteF32(CapacityFraction);
            writer.WriteU32(Tier);
            writer.WriteU32(Image);
        }
    }
}

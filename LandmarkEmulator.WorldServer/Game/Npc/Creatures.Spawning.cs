// Creatures.Spawning.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// Seeding creatures into the world: building a surface region's creatures, spawning and seeding near a point, placing
// one creature, and the region key helpers.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        /// <summary>A region's surface creatures, seeded from its coordinates (land only, above the sea).</summary>
        private static Creature[] Region(uint zone, int rx, int rz)
        {
            long key = Pack(zone, rx, rz);
            if (regions.TryGetValue(key, out Creature[] cached))
                return cached;
            // Seeded per landscape (the home continent keeps its original seed).
            var rng = new Random(Shared.StableHash.Combine(rx * 15485863, rz * 32452843, 0x6b6f ^ (int)(zone == Home ? 0 : zone)));
            var list = new List<Creature>();
            float cx = (rx + 0.5f) * RegionSize, cz = (rz + 0.5f) * RegionSize;
            int biome = TerrainMaterials.BiomeAt(new Vector3(cx, 0f, cz), zone);
            // Launch: only Fiery Fungus on the surface (wiki "Monsters (PvE)"), here and there on land of any biome
            // (VoxelBiomes 47-52); never in the ocean (54).
            if (biome >= 47 && biome <= 52 && rng.NextDouble() < 0.2)
            {
                int count = 1 + rng.Next(2);
                for (int i = 0; i < count; i++)
                {
                    float x = cx + (float)(rng.NextDouble() - 0.5) * 60f, z = cz + (float)(rng.NextDouble() - 0.5) * 60f;
                    if (TerrainHeights.HeightAt(x, z, zone) is not float y || y < 1002f || TerrainHeights.Slope(x, z, 2f, zone) > 0.7f)
                        continue;
                    var global = TerrainEdits.ToGlobal(new Vector3(x, y, z));
                    if (!Claims.MayEdit(0, global.X, global.Y, global.Z, zone) || Graveyards.PreventsSpawning(zone, new Vector3(x, y, z)))
                        continue;
                    Kind kind = FieryFungus;
                    var home = new Vector3(x, y, z);
                    list.Add(new Creature
                    {
                        Guid = GuidBase | ((ulong)key << 8) | (uint)i,
                        RegionKey = key,
                        Zone = zone,
                        TransientId = TransientIds.Next(),
                        Kind = kind,
                        Home = home,
                        Position = home,
                        Yaw = (float)(rng.NextDouble() * Math.PI * 2),
                        Health = kind.MaxHealth,
                        NextWander = GameClock.UtcNow.AddSeconds(rng.NextDouble() * 10)
                    });
                }
            }
            Creature[] result = list.ToArray();
            regions[key] = result;
            return result;
        }

        /// <summary>Puts a creature next to a player (dev/testing): a one-off camp member at the player's position.</summary>
        public static void SpawnNear(Player session, float dx, float dz, string kindName = "kobold")
        {
            if (!kindsByName.TryGetValue(kindName ?? "kobold", out Kind kind))
                kind = DevKind(kindName) ?? KoboldMelee;
            Vector3 at = session.Position + new Vector3(dx, 0f, dz);
            uint zone = session.ZoneId;
            // On the surface: the ground there. Underground (well below it): the player's own height.
            if (TerrainHeights.HeightAt(at.X, at.Z, zone) is float ground && session.Position.Y > ground - 20f)
                at.Y = ground;
            Place(zone, at, kind);
        }

        /// <summary>
        /// Seeds <paramref name="count"/> surface creatures around <paramref name="centre"/> (world NPC quest pockets).
        /// Skips Spire platform, claims, graveyards, sea and steep ground — same rules as random surface fungus.
        /// </summary>
        public static int SeedNear(uint zone, Vector3 centre, string kindName, int count, float minRadius, float maxRadius)
        {
            if (!kindsByName.TryGetValue(kindName ?? "", out Kind kind))
                kind = DevKind(kindName);
            if (kind == null || count <= 0)
                return 0;
            // Only what is missing: the pocket's earlier creatures respawn and stay, so a second seeding (every
            // `npc reload`, once per target) used to add `count` more each time (trace/0695/phaseE4-logic.md F8).
            lock (sync)
                count -= regions.Values.SelectMany(r => r).Count(c => c.Zone == zone && c.Kind == kind && Geometry.Flat(c.Home, centre) <= maxRadius);
            if (count <= 0)
                return 0;
            var rng = new Random(Shared.StableHash.Combine((int)centre.X, (int)centre.Z, (int)zone ^ kind.Model.GetHashCode()));
            int placed = 0;
            for (int attempt = 0; attempt < count * 12 && placed < count; attempt++)
            {
                double ang = rng.NextDouble() * Math.PI * 2;
                float dist = minRadius + (float)rng.NextDouble() * Math.Max(0.1f, maxRadius - minRadius);
                float x = centre.X + MathF.Cos((float)ang) * dist;
                float z = centre.Z + MathF.Sin((float)ang) * dist;
                if (Spire.Covers(zone, x, z))
                    continue;
                if (TerrainHeights.HeightAt(x, z, zone) is not float y || y < 1002f || TerrainHeights.Slope(x, z, 2f, zone) > 0.7f)
                    continue;
                var at = new Vector3(x, y, z);
                if (Graveyards.PreventsSpawning(zone, at))
                    continue;
                var global = TerrainEdits.ToGlobal(at);
                if (!Claims.MayEdit(0, global.X, global.Y, global.Z, zone))
                    continue;
                if (Place(zone, at, kind))
                    placed++;
            }
            return placed;
        }

        private static bool Place(uint zone, Vector3 at, Kind kind)
        {
            long key = Pack(zone, (int)MathF.Floor(at.X / RegionSize), (int)MathF.Floor(at.Z / RegionSize));
            Creature c;
            lock (sync)
            {
                Creature[] existing = Region(zone, (int)MathF.Floor(at.X / RegionSize), (int)MathF.Floor(at.Z / RegionSize));
                // A free guid index (200-255), as story creatures take theirs: 200 + the region's count named an index
                // still in use once a creature of the region had been removed (two creatures, one guid; F8).
                int free = Enumerable.Range(200, 56).FirstOrDefault(i => existing.All(m => (m.Guid & 0xFF) != (ulong)i));
                if (free == 0)
                    return false;
                c = new Creature
                {
                    Guid = GuidBase | ((ulong)key << 8) | (uint)free,
                    RegionKey = key,
                    Zone = zone,
                    TransientId = TransientIds.Next(),
                    Kind = kind,
                    Home = at,
                    Position = at,
                    Health = kind.MaxHealth,
                    NextWander = GameClock.UtcNow.AddSeconds(5)
                };
                regions[key] = existing.Append(c).ToArray();
            }
            foreach (Player s in ViewersOf(c))
                SendSpawn(s, c);
            return true;
        }

        /// <summary>
        /// Horizontal distance from a point to the nearest edge of a region (0 inside it).
        /// </summary>
        private static float RegionDistance(int rx, int rz, Vector3 p)
        {
            float cx = Math.Clamp(p.X, rx * RegionSize, (rx + 1) * RegionSize);
            float cz = Math.Clamp(p.Z, rz * RegionSize, (rz + 1) * RegionSize);
            return MathF.Sqrt((p.X - cx) * (p.X - cx) + (p.Z - cz) * (p.Z - cz));
        }

        // Region key: the landscape in bits 32+ (0 = the home continent), region x and z in 16 bits each.
        private static long Pack(uint zone, int rx, int rz) =>
            ((long)(zone == Home ? 0 : zone) << 32) | ((long)(ushort)(short)rx << 16) | (ushort)(short)rz;

        private static (uint, int, int) Unpack(long key)
        {
            uint code = (uint)(key >> 32);
            return (code == 0 ? Home : code, (short)(ushort)(key >> 16), (short)(ushort)key);
        }
    }
}

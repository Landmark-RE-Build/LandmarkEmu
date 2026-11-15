// Creatures.Caverns.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// The Chaos Caverns' creature groups: where a cavern's floor is, building its group (monsters and an outpost's
// garrison), rebuilding it when the cavern gets its outpost, and the cavern resource drops.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        private const ulong CavernGuidBase = EntityGuids.CavernCreature;
        /// <summary>A cavern's group is shown within this distance (3D) and dropped beyond the second.</summary>
        private const float CavernViewRange = 150f, CavernDropRange = 200f;

        /// <summary>
        /// The floor under a cavern's middle (cached in <see cref="Caves.FloorOf"/>, on its own landscape's cave pieces): where
        /// its group stands, and what streaming measures to.
        /// </summary>
        private static Vector3 CavernFloor(int index) => Caves.FloorOf(index);

        /// <summary>A cavern's monsters: a Chomper (two at times), two Slaugs, an Abomination and two Fiery Fungus.</summary>
        private static Creature[] CavernGroup(int index)
        {
            if (cavernGroups.TryGetValue(index, out Creature[] group))
                return group;
            (Vector3 inAir, uint biome) = Caves.Caverns[index];
            // Its landscape (the home continent's caverns come first; F2: every landscape with caves).
            uint zone = Caves.ZoneOf(index);
            // The cavern's middle is open air from about 76 m below to 75 m above the piece's origin: its floor can be
            // far below the arrival point, so the group stands around the floor under it.
            Vector3 centre = CavernFloor(index);
            var rng = new Random(index * 7919 + 17);
            (Kind chomper, Kind slaug) = CavernKinds(biome);
            var plan = new List<Kind> { chomper, slaug, slaug, Abomination, FieryFungus, FieryFungus };
            if (rng.NextDouble() < 0.5)
                plan.Add(chomper);
            var list = new List<Creature>();
            for (int i = 0; i < plan.Count; i++)
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    double a = rng.NextDouble() * Math.PI * 2, r = 6 + rng.NextDouble() * 22;
                    if (Caves.FloorNear(centre + new Vector3((float)(Math.Cos(a) * r), 2f, (float)(Math.Sin(a) * r)), 10f, zone) is not Vector3 at)
                        continue;
                    // Not inside a cavern graveyard's area (its "Prevent Spawning" property, Graveyards.PreventsSpawning).
                    if (Graveyards.PreventsSpawning(zone, at))
                        continue;
                    list.Add(new Creature
                    {
                        Guid = CavernGuidBase | ((ulong)index << 8) | (uint)i,
                        Zone = zone,
                        TransientId = TransientIds.Next(),
                        Kind = plan[i],
                        Cavern = index,
                        Home = at,
                        Position = at,
                        Yaw = (float)(rng.NextDouble() * Math.PI * 2),
                        Health = plan[i].MaxHealth,
                        NextWander = GameClock.UtcNow.AddSeconds(rng.NextDouble() * 10)
                    });
                    break;
                }
            // An outpost's garrison: the ruin template's own spawners, each creature at its spawner's spot (the builder put
            // them on the ruin's floors: no random placement, so none ends up inside a wall, P5924); the BOSS is the Elite
            // (boss display). Cave monster spawners in the ruin give the cavern's own kinds (the fungus explodes).
            int g = 0;
            foreach ((uint spawner, string name, bool boss, Vector3 spot) in Outposts.GarrisonFor(index))
            {
                Kind kind = name.Contains("Fung", StringComparison.OrdinalIgnoreCase) ? FieryFungus
                    : name.Contains("Abomination", StringComparison.OrdinalIgnoreCase) ? Abomination
                    : name.Contains("Chomper", StringComparison.OrdinalIgnoreCase) ? chomper
                    : name.Contains("Slaug", StringComparison.OrdinalIgnoreCase) ? slaug
                    : SpawnerKind(name, spawner);
                if (kind == null)
                    continue;
                {
                    Vector3 at = spot;
                    list.Add(new Creature
                    {
                        Guid = CavernGuidBase | ((ulong)index << 8) | (uint)(100 + g++),
                        Zone = zone,
                        TransientId = TransientIds.Next(),
                        Kind = boss ? kind with { Name = "Elite " + kind.Name, MaxHealth = kind.MaxHealth * 2 } : kind,
                        Cavern = index,
                        Boss = boss,
                        Home = at,
                        Position = at,
                        Yaw = (float)(rng.NextDouble() * Math.PI * 2),
                        Health = boss ? kind.MaxHealth * 2 : kind.MaxHealth,
                        NextWander = GameClock.UtcNow.AddSeconds(rng.NextDouble() * 10)
                    });
                }
            }
            group = list.ToArray();
            cavernGroups[index] = group;
            return group;
        }

        /// <summary>
        /// A cavern got its outpost after its group was made (another landscape's outposts are placed in the background,
        /// Outposts.TakeArrivals): the group is dropped from every player who has it and made again, with the garrison, when
        /// they stream it next (a second later).
        /// </summary>
        public static void CavernChanged(int index)
        {
            var drops = new List<(Player Session, ulong Guid)>();
            lock (sync)
            {
                if (!cavernGroups.Remove(index, out Creature[] old))
                    return;
                // The new group reuses the guids: the lookup must not find the old creatures any more.
                byGuid = new Dictionary<ulong, Creature>();
                foreach ((Player session, HashSet<int> caverns) in cavernsSent)
                    if (caverns.Remove(index))
                        drops.AddRange(old.Where(OnClient).Select(c => (session, c.Guid)));
            }
            foreach ((Player session, ulong guid) in drops)
                RemoveFor(session, guid);
        }

        // ---- Chaos Cavern resources (TASKS 6.16) ------------------------------------------------------------------------
        // Chaos Cavern enemies drop random resources (1 Apr 2016, P4353), and their rare resource rate was retuned (13
        // Apr 2016, P4536) [P]. Which resources: the underground ones of the
        // wiki "Resources" table (Location "Underground" or "Surface and Underground") [P]: Iron 36, Silver 37, Gold 39,
        // Obsidian 49, Alabaster 50 (uncommon metals / stone) and the gemstones Ruby 58, Emerald 56, Diamond 59, taken as
        // the "rare resources" [I: the notes don't name them; gems are the scarcest underground finds]. Common Stone / Dirt
        // are left out (the fungus blast already drops them). Amounts and rates are ours (live's were server data,
        // OPEN-LEADS L120).

        /// <summary>One random cavern resource reward (<see cref="ContentTables"/> cavern-resources.json).</summary>
        private static (uint, uint) CavernResource() => ContentTables.RollCavernResource(random);
    }
}

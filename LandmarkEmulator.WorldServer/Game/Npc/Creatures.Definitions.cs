// Creatures.Definitions.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// Creature kinds: the lazily built cavern and surface kinds (Fiery Fungus, Abomination, the biome's Chomper and Slaug),
// kinds made from spawner props, the dev and admin-menu kind names, and model lookups by prop.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        private static uint ModelOf(uint prop, uint fallback) => Props.ModelOf(prop) is uint m and not 0 ? m : fallback;

        private static Kind fieryFungus, abomination;

        /// <summary>
        /// Fiery Fungus ("boom shroom"): inflates and explodes in fire. Loot: "tree loot on death, with a low chance to
        /// occasionally drop rare loot (it continues to also drop destroyed terrain loot if it explodes)" (P3522): Tree
        /// Fiber and Sap, plus the dirt / rock of the blast (amounts ours); the rare roll is in <see cref="ExplodeLoot"/>.
        /// </summary>
        private static Kind FieryFungus => fieryFungus ??= new("Fiery Fungus", ModelOf(869, ModelOf(1950, 0)), 150, 180,
            "fiery_fungus", Behaviour.Exploder);

        /// <summary>Abomination: slithers close, then spits poison goo from a distance (Affliction).</summary>
        private static Kind Abomination => abomination ??= new("Abomination", ModelOf(1438, 1337), 600, 60,
            "abomination", Behaviour.Ranged);

        /// <summary>
        /// The cave biome's Chomper and Slaug (VoxelBiomes caverns → the props' biome variants: 41 Ancient Forest →
        /// Forest Chomper / Wood Slaug, 62 Deciduous → Putrid / Rotten, 63 Volcanic → Scorched / Magma, 45 Crystal →
        /// Frozen / Pale, others Mossy / Creeper).
        /// </summary>
        private static (Kind Chomper, Kind Slaug) CavernKinds(uint biome)
        {
            lock (cavernKinds)
            {
                if (cavernKinds.TryGetValue(biome, out var kinds))
                    return kinds;
                (uint chomper, string chomperName, uint slaug, string slaugName) = biome switch
                {
                    41 => (490u, "Forest Chomper", 1711u, "Wood Slaug"),
                    62 => (1523u, "Putrid Chomper", 1716u, "Rotten Slaug"),
                    63 => (1520u, "Scorched Chomper", 1696u, "Magma Slaug"),
                    45 => (1522u, "Frozen Chomper", 1706u, "Pale Slaug"),
                    _ => (1521u, "Mossy Chomper", 1701u, "Creeper Slaug")
                };
                kinds = (new Kind(chomperName, ModelOf(chomper, 461), 900, 90, "cavern_chomper", Behaviour.Stationary),
                    new Kind(slaugName, ModelOf(slaug, 1241), 650, 70, "cavern_slaug"));
                cavernKinds[biome] = kinds;
                return kinds;
            }
        }

        /// <summary>
        /// Every named kind the admin menu can spawn: <see cref="kindsByName"/> then the fixed <see cref="DevKind"/>
        /// aliases (id = the <c>creature</c> argument, name = what to show).
        /// </summary>
        public static IReadOnlyList<object> AdminSpawnKinds()
        {
            var rows = new List<object>(kindsByName.Count + namedDevKinds.Length);
            foreach (KeyValuePair<string, Kind> kv in kindsByName.OrderBy(k => k.Value.Name, StringComparer.OrdinalIgnoreCase))
                rows.Add(new { id = kv.Key, name = kv.Value.Name });
            foreach ((string id, string name) in namedDevKinds)
            {
                if (kindsByName.ContainsKey(id))
                    continue;
                rows.Add(new { id, name });
            }
            return rows;
        }

        /// <summary>A prop's internal name (spawner props name their creature: "Spawner: Ruins: Barren Melee …").</summary>
        public static string PropName(uint propId) => Props.InternalName(propId) ?? "";

        private static Kind catapult, healer;

        /// <summary>Dev "creature" kinds that are built on first use (their models come from the prop dump).</summary>
        private static Kind DevKind(string name) => name?.ToLowerInvariant() switch
        {
            "fungus" => FieryFungus,
            "abomination" => Abomination,
            "chomper" => CavernKinds(41).Chomper,
            "woodslaug" => CavernKinds(41).Slaug,
            "catapult" => catapult ??= SpawnerKind("Highfall Catapult", HighfallCatapultProp),
            // A healer (radiance bolts; TASKS 6.21): the first spawner prop named as one that has a model (PropDefs through
            // the GameTables facade since step S10 of the rework, the same rows in the same order).
            "healer" => healer ??= GameTables.PropDefs.Entries
                .Select(e => (Id: e.Id, Name: PropName(e.Id))).Where(e => IsHealerName(e.Name) && Props.ModelOf(e.Id) != 0)
                .Select(e => SpawnerKind(e.Name, e.Id)).FirstOrDefault(k => k != null && k.Healer),
            // p<prop id>: what that spawner prop spawns (e.g. p2704 Barren Ranged).
            string p when p.Length > 1 && p[0] == 'p' && uint.TryParse(p[1..], out uint pid) => SpawnerKind(PropName(pid), pid),
            _ => null
        };

        /// <summary>
        /// The creature a story spawner makes. Every creature prop ("Spawner: Ruins: Barren Melee (100 Limit)" and the
        /// like — the same spawners live's player-built Outposts used) shows its creature's own model (prop dump: e.g.
        /// 1899 Abomination → model 1337, 1904 Chomper → 461, 2711 Scalewind BOSS → 1575, 2730 Stoneskin BOSS GIANTS →
        /// 1490), so the creature uses that model and the spawner's name; its strength follows the role in the name
        /// (Patroller, Melee, Ranged, Caster, BOSS). Live's creature stats were server data; these are ours.
        /// </summary>
        private static Kind SpawnerKind(string spawnerName, uint propId)
        {
            uint model = Props.ModelOf(propId);
            if (model == 0)
                return null;
            string n = spawnerName ?? "";
            string name = System.Text.RegularExpressions.Regex.Replace(n, @"^(prop: internal: )?Spawner:\s*(Ruins:\s*)?", "",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            name = System.Text.RegularExpressions.Regex.Replace(name, @"\s*\(\d+ Limit\)\s*$", "").Trim();
            bool boss = n.Contains("BOSS", StringComparison.Ordinal);
            // Combat hardware (PropCategory 121): the Target Dummy stands and swings (ThinkDummy); mines and the Vine Trap
            // are hazards that go off like a Fiery Fungus (ThinkFungus). Neither drops loot.
            if (propId is TargetDummyProp or RuinTargetDummyProp)
                return new Kind(name.Length > 0 ? name : "Target Dummy", model, DummyHealth, 0, "none", Behaviour.Dummy, Prop: propId);
            if (propId is ProximityMineProp or RuinProximityMineProp or VineTrapProp or RuinVineTrapProp)
                return new Kind(name.Length > 0 ? name : "Proximity Mine", model, MineHealth, MineDamage, "none", Behaviour.Exploder, Mine: true);
            // A story Fiery Fungus (creature prop 2613, ruin spawner 1909) explodes as the world's do: P5269 calls fungi
            // "non-pathing creatures". Its loot and blast are the world fungus's (P3522).
            if (n.Contains("Fung", StringComparison.OrdinalIgnoreCase))
                return new Kind(name.Length > 0 ? name : "Fiery Fungus", model, FieryFungus.MaxHealth, FieryFungus.Damage,
                    "fiery_fungus", Behaviour.Exploder);
            // The Highfall Catapult (2941, combat hardware): a siege engine (ThinkSiege, TASKS 3.13). An Elite with Fire
            // affinity (wiki). Soft-nudge loot in ContentTables highfall_catapult [P capture Courage].
            if (propId == HighfallCatapultProp || n.Contains("Catapult", StringComparison.OrdinalIgnoreCase))
                return new Kind(name.Length > 0 ? name : "Highfall Catapult", model, 1600, 120,
                    "highfall_catapult", Behaviour.Siege);
            // Healers (Shaman / Priestess / Riftmender, TASKS 6.21): ranged casters that heal their side (TryHeal).
            bool healer = IsHealerName(n);
            // Outpost archers and casters shoot (P5727: outpost NPCs stop shooting through walls [P];
            // audit-outposts-695.md F4): Ranged / Archer / Caster spawners get the ranged behaviour and a projectile.
            uint projectile = healer ? 0 : RangedProjectileFor(n);
            Behaviour style = healer || projectile != 0 ? Behaviour.Ranged : Behaviour.Melee;
            (uint health, uint damage) = boss ? (2400u, 110u)
                : healer ? (420u, 40u)
                : n.Contains("Caster", StringComparison.OrdinalIgnoreCase) ? (420u, 55u)
                : n.Contains("Ranged", StringComparison.OrdinalIgnoreCase) ? (450u, 50u)
                : n.Contains("Patroller", StringComparison.OrdinalIgnoreCase) ? (380u, 35u)
                : n.Contains("Chomper", StringComparison.OrdinalIgnoreCase) ? (700u, 70u)
                : n.Contains("Stag", StringComparison.OrdinalIgnoreCase) || n.Contains("Deer", StringComparison.OrdinalIgnoreCase) ? (200u, 0u)
                : (550u, 50u);
            name = boss ? name.Replace("BOSS", "").Replace("GIANTS", "Giant").Trim() : name;
            // Soft-nudge: essence-forward vs ore-heavy default [P capture Courage / forum xf:603072]; see creature-kills.json.
            return new Kind(name.Length > 0 ? name : "Creature", model, health, damage,
                "default_humanoid", style, Healer: healer, Projectile: projectile, Prop: propId);
        }
    }
}

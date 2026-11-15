// Abilities.Harvesting.cs: part of the partial class Abilities (main file: Abilities.cs).
//
// Gathering tools: reach, tool stats and display stats, harvest damage, the swing throttle per player, the held tool,
// dig radius, ore chance, mining and excavation, and which abilities are harvest swings.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class Abilities
    {
        /// <summary>How far this player's gathering tools reach (base + Reach stat), metres.</summary>
        public static float ToolReach(Player session) => BaseToolReach + Buffs.Apply(session, 15, 0f);

        /// <summary>Width of the sickle's harvest wedge, degrees (not known from captures).</summary>
        private const float SickleArcDegrees = 90f;

        /// <summary>Outer reach of the sickle's harvest wedge, metres; the server accepts plants a little further out.</summary>
        private const float SickleReach = 5f;

        /// <summary>Health a voxel loses per pick swing, percent.</summary>
        public const float HarvestDamagePerSwing = 34f;

        private static ToolStats StatsOf(uint tool) => toolStats.GetValueOrDefault(tool, DefaultTool);

        /// <summary>
        /// A gathering tool's stats as its item record shows them (ItemRandom stat list, see Inventory.FillDefinition):
        /// harvesting area (stat 3), harvest speed (13), harvest damage (12). The live Adventurer's Pick and Axe showed
        /// 100 / 60 / 80 (SendSelf.bin; ours still 50, OPEN-LEADS L243); area scales with the dig radius (10 dm = 100), speed
        /// is the tool's, damage
        /// <see cref="ToolHarvestDamage"/>. Null for items that aren't in the tool table.
        /// </summary>
        public static (float Area, float Speed, float Damage)? ToolDisplayStats(uint item)
            => toolStats.TryGetValue(item, out ToolStats t) ? ((float)(t.Radius * 10), t.Speed, ToolHarvestDamage(item)) : null;

        /// <summary>
        /// A tool's Harvesting Damage (stat 12), the health an axe swing takes off a tree (Gathering.Health.cs): the live
        /// Adventurer's 80 (SendSelf.bin) for every tool [P for the Adventurer's, I for the rest: no other tool's stats are on
        /// disk]; the Goliath Axe 1.5 × ("more resources per swing, but swings slower", wiki; its wood is 1.5 × too) [I].
        /// </summary>
        public static float ToolHarvestDamage(uint tool) => tool == 3261 ? Gathering.AxeDamage * 1.5f : Gathering.AxeDamage;

        /// <summary>
        /// A player left (Combat.WeaponCombat.Forget, from PlayerManager.Leave): their harvest pace goes. It was never
        /// removed, so every session that swung a tool once stayed in memory with its inventory (bughunt-combat.md B9).
        /// </summary>
        public static void Forget(Player session) => lastSwing.TryRemove(session, out _);

        /// <summary>
        /// Is this swing sooner than the tool allows? Interval = 50 / harvest speed seconds (the tool's speed raised by
        /// buffs such as the Potion of Nimble Harvesting), with a little slack for network jitter. Records the swing
        /// when it's allowed.
        /// </summary>
        private static bool TooSoon(Player session, uint tool)
        {
            float speed = Buffs.Apply(session, 13, StatsOf(tool).Speed);
            var interval = TimeSpan.FromSeconds(50.0 / Math.Max(1f, speed) * 0.85);
            DateTime now = GameClock.UtcNow;
            if (lastSwing.TryGetValue(session, out DateTime last) && now - last < interval)
                return true;
            lastSwing[session] = now;
            return false;
        }

        /// <summary>The gathering tool the player holds (main hand), or 0.</summary>
        private static uint HeldToolOf(Player session)
            => session.Inventory.Items.Where(i => i.Container == Inventory.Inventory.EquippedContainer)
                .Select(i => ItemDefinitionManager.Get(i.ItemDefinitionId))
                .FirstOrDefault(d => d != null && d.Abilities.Any(a => IsHarvestAbility(a.AbilityId)))?.Id ?? 0;

        /// <summary>Dig radius of a pick (decimetres).</summary>
        private static double DigRadius(uint pickItem) => StatsOf(pickItem).Radius;

        /// <summary>The Charmed Pick: "chance to find recipes, special resources": ore turns up more often.</summary>
        private static double OreChance(uint pickItem) => pickItem == 3254 ? 0.5 : 0.35;


        /// <summary>
        /// A pick swing: carve a sphere of air at the target, push the changed cells to everyone and give the player
        /// what was dug: the biome's surface materials (TerrainMaterials), Stone when deep, one item per four
        /// voxels removed.
        /// </summary>
        public static void Mine(Player session, uint pickItem, System.Numerics.Vector3 target, bool collect = true)
            => Excavate(session, target, DigRadius(pickItem), collect, digOn: true, ToolReach(session) + ReachSlack, OreChance(pickItem));

        /// <summary>
        /// Digs a sphere out of the terrain for a player (picks, pulverizers, dynamite): checks reach and build-site
        /// rights, carves <paramref name="radius"/> (decimetres) at the target, pushes the changed cells to everyone and,
        /// when <paramref name="collect"/>, gives what was dug (raised by the Harvest Bonus stat) with chunks flying to
        /// the player. <paramref name="digOn"/>: a swing into air digs on along the aim (held-button mining).
        /// <para>
        /// <paramref name="explosive"/> (dynamite): a temporary destruction tool (0.695, TASKS 2.1 / 2.6;
        /// <see cref="VoxelDestruction"/>). It works on a build site in Play Mode unless the site's Play Mode Rules (bit 4)
        /// or a Linking Area (row 102) block it there, carving the owner's building too (in the destruction layer, so it
        /// comes back when it heals) and collecting nothing on the site; refused at the target it answers EffectEnd
        /// result 9 (8 on a site in Edit Mode, inferred). It heals after <paramref name="healDelay"/> (dynamite 100 s,
        /// P6037). Every other tool stays a gathering tool: refused on every site and kept out of sites at their edges.
        /// </para>
        /// Returns the voxels removed, or -1 when a site refused the destruction (the client was answered already).
        /// </summary>
        public static int Excavate(Player session, System.Numerics.Vector3 target, double radius, bool collect, bool digOn, float reach,
            double oreChance = 0.35, bool explosive = false, TimeSpan? healDelay = null)
        {
            uint zone = session.ZoneId;
            if (System.Numerics.Vector3.Distance(target, session.Position) > reach)
            {
                log.Debug($"{session.CharacterName} swung at terrain {target} too far away.");
                return 0;
            }
            var global = TerrainEdits.ToGlobal(target);
            if (explosive)
            {
                // Temporary destruction: decided at the target by the site's mode, Play Mode Rules and Linking Areas.
                VoxelDestruction.Verdict verdict = VoxelDestruction.At(zone, global.X, global.Y, global.Z);
                if (verdict is VoxelDestruction.Verdict.EditMode or VoxelDestruction.Verdict.Blocked)
                {
                    VoxelDestruction.Refuse(session, verdict);
                    return -1;
                }
                // "This change does not impact the ability to harvest resources on your Site. (Still not possible.)"
                if (verdict == VoxelDestruction.Verdict.Allowed)
                    collect = false;
            }
            // No gathering inside any build site, the player's own included (wiki Gathering: nothing can be gathered
            // inside any build site's boundary; the pick's ring turns red there). Building
            // tools change site terrain instead. The live server's text: Harvest.Fail.InClaim (562568).
            else if (Claims.IsInsideAny(session.ZoneId, global.X, global.Y, global.Z))
            {
                log.Info($"{session.CharacterName} tried to mine inside a build site.");
                // The client's own on-screen harvest failure, as for every refused harvest: "You cannot harvest here."
                Gathering.HarvestFail(session, Gathering.HarvestNotAllowed);
                return 0;
            }
            // Not beside the Portal Spire (P4425; text 560944).
            if (!Spire.MayEdit(session.PlayerGuid, zone, (global.X - radius, global.Y - radius, global.Z - radius),
                    (global.X + radius, global.Y + radius, global.Z + radius)))
                return 0;
            // Which voxels of the sphere may go (global dm voxel centres): dynamite stops where a site does not allow
            // destruction; gathering tools stop at every site boundary. Null: no site near, no filter. The dig-on steps
            // below move the (local, metre) target up to 3 × radius × 0.7 m with radius in dm, so the box (dm) covers
            // 3 × 0.7 × 10 = 21 radii beyond the sphere.
            double span = radius * (digOn ? 22.1 : 1.1);
            var near = (global.X - span, global.Y - span, global.Z - span);
            var far = (global.X + span, global.Y + span, global.Z + span);
            VoxelFilter allowed = explosive ? VoxelDestruction.MaskFor(zone, near, far)
                : VoxelDestruction.OutsideSites(zone, near, far);
            uint expected = TerrainMaterials.YieldAt(target, session.Position, random, zone);
            // Hole walls in the local biome's material for what is dug (its sand, dirt or rock); the forest set
            // where the biome tables have none. Only the old solid-shell dig (dev "digmode 5") uses it: the default
            // dig leaves the walls the client's own ground (TerrainEdits.SurfaceVertices).
            ushort shell = TerrainMaterials.WallMaterialAt(target, expected, zone)
                ?? (ushort)(expected switch { 46 => 289, 45 => 287, _ => 297 });
            var oreMined = new Dictionary<ushort, int>();
            var oreCells = new HashSet<ulong>();
            IEnvironmentServer env = Terrain.EnvironmentServer.Instance;
            (List<ulong> cells, int voxels) = env.Sphere(target, radius, 0, zone, oreMined, oreCells, shell, allowed, explosive, healDelay);
            // A swing right after the last one still aims at the old surface (the client hasn't re-cast its ring onto
            // the new hole yet): dig on along the swing instead of hitting air. Every swing must change the terrain,
            // because the client only re-checks a held mouse button when its cursor target changes.
            var along = System.Numerics.Vector3.Normalize(target - (session.Position + new System.Numerics.Vector3(0, 1.6f, 0)));
            for (int step = 1; digOn && voxels == 0 && step <= 3 && !float.IsNaN(along.X); step++)
            {
                target += along * (float)(radius * 0.7);
                (cells, voxels) = env.Sphere(target, radius, 0, zone, oreMined, oreCells, shell, allowed, explosive, healDelay);
            }
            if (cells.Count == 0 || voxels == 0)
                return 0;
            Terrain.ZoneTerrain.Broadcast(cells, zone);
            // Digging into a Chaos Cavern outpost: its creatures' navigation gets the holes (Pathing.Dug, OPEN-LEADS L133).
            Pathing.Dug(zone, cells);
            if (!collect)
            {
                log.Debug($"{session.CharacterName} pulverized {voxels} voxels in {cells.Count} cell(s).");
                return voxels;
            }
            // One item per voxel dug, the rate building costs (BuildMaterials.VoxelsPerItem, the client's own count).
            // Harvest Bonus (stat 17, e.g. Potion of Minor Yield +10): that many percent more; the Harvestron more again.
            uint yield = (uint)Math.Max(1, voxels / BuildMaterials.VoxelsPerItem * (1f + Buffs.Apply(session, 17, 0f) / 100f)
                * Gathering.ToolYieldBonus(HeldToolOf(session)) * Durability.ToolStrength(session));   // a broken pick: half (6.53, as axes)
            uint item = expected;
            // Ore: the vein voxels the swing dug out (OreVeins), one item per VoxelsPerOre voxels (at least one), and
            // the rest of the swing's yield in the ground's own material.
            int oreVoxels = oreMined.Values.Sum();
            if (oreVoxels > 0)
            {
                env.DisturbVeins(oreCells, zone);
                foreach (var byItem in oreMined.GroupBy(o => env.OreItemFor(o.Key)).Where(g => g.Key != 0))
                {
                    int n = byItem.Sum(o => o.Value);
                    uint oreYield = (uint)Math.Max(1, n / OreVeins.VoxelsPerOre * (1f + Buffs.Apply(session, 17, 0f) / 100f));
                    Gathering.GiveHarvest(session, byItem.Key, oreYield);
                    Achievements.Harvested(session, byItem.Key, oreYield);
                    item = byItem.Key;
                }
                yield = (uint)Math.Max(0, (voxels - oreVoxels) / 4);
            }
            if (yield > 0)
            {
                Gathering.GiveHarvest(session, expected, yield);
                Achievements.Harvested(session, expected, yield);
            }
            if (collect)
            {
                Gathering.RollDrops(session, rich: oreVoxels > 0, HeldToolOf(session));
                Gathering.AfterUse(session, HeldToolOf(session));
            }
            // The resource chunks that pop out of the hole and fly into the player (one per few items, at most 3).
            uint chunks = Math.Clamp(yield / 5, 1, 3);
            for (int i = 0; i < chunks; i++)
                LootPinatas.SpawnChunk(session, target + new System.Numerics.Vector3(0, 0.5f, 0), item, Math.Max(1, yield / chunks));
            log.Debug($"{session.CharacterName} dug {voxels} voxels in {cells.Count} cell(s) "
                + $"({TerrainMaterials.BiomeName(TerrainMaterials.BiomeAt(target, zone))}) for {yield} × item {expected}"
                + (oreVoxels > 0 ? $" and ore {string.Join(", ", oreMined.Select(o => $"{o.Value} voxels of {o.Key} (item {env.OreItemFor(o.Key)})"))}." : "."));
            return voxels;
        }

        /// <summary>A gathering tool's swing (pick, axe, sickle, pulverizer, extractor), not a combat ability.</summary>
        public static bool IsHarvestAbility(uint ability)
            => MiningAbilities.Contains(ability) || LoggingAbilities.Contains(ability) || ReapingAbilities.Contains(ability)
               || IsPulverizer(ability) || ExtractorAbilities.Contains(ability);

        /// <summary>Pulverizers' drill abilities (Mechanized 162, Powered 164, Laser-Assisted 166, Atomic 168).</summary>
        public static bool IsPulverizer(uint ability) => ability is 162 or 164 or 166 or 168;
    }
}

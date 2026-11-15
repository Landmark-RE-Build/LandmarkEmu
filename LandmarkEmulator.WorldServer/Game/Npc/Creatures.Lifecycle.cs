// Creatures.Lifecycle.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// A creature's death and return: the kill (loot bags, credit, goals, despawn), loot rolls, who fought it, respawning
// and its delay, creature-on-creature damage, and leaving its region.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        /// <summary>An exploded fungus's bag for the player who set it off: its loot and, rarely, a recipe (P3522).</summary>
        private static List<(uint, uint)> ExplodeLoot(Creature c, Player trigger)
        {
            var loot = RollLoot(c.Kind);
            if (random.NextDouble() < ContentTables.KillExtrasTable().FungusRareChance
                && RecipeBook.RandomUnknownRecipeItem(trigger, random) is uint recipe and not 0)
                loot.Add((recipe, 1u));
            // Its Fire Essence on the session curve like every essence (P4776, TASKS 6.17).
            return Pacing.PaceEssences(loot, trigger, random);
        }

        /// <summary>
        /// A creature reached 0 hit points: it stops, is removed from its viewers, the killer gets its loot, and it waits to
        /// respawn.
        /// </summary>
        private static void Kill(Creature c, Player killer)
        {
            Combat.Statuses.Clear(c.Guid);
            Combat.BlockStance.Forget(c.Guid);   // removed from its viewers below, with the stance
            lock (sync)
            {
                c.State = State.Dead;
                c.Target = null;
                c.RespawnAt = GameClock.UtcNow + RespawnDelay(c);
            }
            foreach (Player s in ViewersOf(c))
                RemoveFor(s, c.Guid);
            if (c.Story)
            {
                RemoveFromRegion(c);
                StoryTools.CreatureDied(c.Guid, killer);
            }
            if (c.Boss && c.Cavern >= 0)
                Outposts.EliteDied(c.Cavern, killer);
            if (killer == null)
            {
                // No player made the kill (another creature, a hazard's blast, a Damage Node): nothing drops (P4719).
                log.Info($"A {c.Kind.Name} died.");
                return;
            }
            if (c.Kind.Style == Behaviour.Dummy || c.Kind.Mine)
            {
                // A practice dummy (or a mine) is no monster: no loot, no kill goals (ours: "killed" in quotes, P5445).
                InstancedGames.CreatureKilled(killer);
                log.Info($"{killer.CharacterName} \"killed\" a {c.Kind.Name}.");
                return;
            }
            // The loot drops as a bag where the creature fell; the killer collects it by walking over it.
            var loot = RollLoot(c.Kind);
            ContentTables.KillExtras extras = ContentTables.KillExtrasTable();
            // NPCs may drop campfires (P3583); the rate is ours (ContentTables killExtras).
            if (!c.Story && random.NextDouble() < extras.CampfireChance)
                loot.Add((extras.CampfireItem, 1u));
            if (!c.Story && RareDrops.Beacon(random) is uint beacon and not 0)
                loot.Add((beacon, 1u));
            // Every activity that gives loot, harvesting or combat, may also give Lumens and recipes (21 Mar 2016,
            // P4169; recipes from fighting, P4166 / P4224), on the session curve (Pacing).
            // Rates ours, as gathering's (ContentTables killExtras).
            if (!c.Story)
            {
                if (random.NextDouble() < extras.LumenChance * Pacing.Factor(killer))
                {
                    uint lMin = Math.Min(extras.LumenMin, extras.LumenMax);
                    uint lMax = Math.Max(extras.LumenMin, extras.LumenMax);
                    loot.Add((Health.LumenItem, (uint)random.Next((int)lMin, (int)lMax + 1)));
                }
                if (random.NextDouble() < extras.RecipeChance && RecipeBook.RandomUnknownRecipeItem(killer, random) is uint recipe and not 0)
                    loot.Add((recipe, 1u));
                // A Barren also rolls for one of the twelve "Recipe: Barren …" items (L44, user 2026-10-17: the non-elite
                // Barren props are unlocked by drops; more unlock through fighting, P4224): 1 % a kill, 30 % from a
                // Barren
                // Outpost Elite [I rates, BarrenRecipes].
                if (BarrenRecipes.RollFor(killer, c.Kind.Name, c.Boss && c.Cavern >= 0, random) is uint barren and not 0)
                    loot.Add((barren, 1u));
            }
            // An Outpost Elite drops "significantly more loot" (25 May 2016, P5628; recipes up, P5014): its kind's loot
            // three times over, a recipe at 30 %, essences, Adventure Essence and Lumens (amounts ours, like the Lost
            // Crystal's).
            if (c.Boss && c.Cavern >= 0)
            {
                for (int i = 0; i < 2; i++)
                    loot.AddRange(RollLoot(c.Kind));
                if (random.NextDouble() < 0.3 && RecipeBook.RandomUnknownRecipeItem(killer, random) is uint eliteRecipe and not 0)
                    loot.Add((eliteRecipe, 1u));
                loot.Add((MonsterEssence, (uint)random.Next(2, 5)));
                loot.Add((Gathering.AdventureEssence, (uint)random.Next(2, 5)));
                loot.Add((Health.LumenItem, (uint)random.Next(3, 8)));
            }
            // An Outpost elite (a boss in a Chaos Cavern): the rare Lop Ear Bunny figurine (P6143).
            if (c.Boss && c.Cavern >= 0 && random.NextDouble() < RareDrops.LopEarChance)
            {
                loot = loot.Append((Inventory.ServerItemIds.LopEarBunnyFigurine, 1u)).ToList();
                log.Info($"{killer.CharacterName}: the Lop Ear Bunny dropped from {c.Kind.Name}.");
            }
            // Chaos Cavern monsters (the cavern group and the outpost garrison) drop a random resource, sometimes a rare one
            // (TASKS 6.16): one roll per kill, three for an Elite (its "significantly more loot", P5628).
            if (c.Cavern >= 0)
                for (int i = c.Boss ? 3 : 1; i > 0; i--)
                    loot.Add(CavernResource());
            // Essences on the play-session curve (26 Apr 2016, P4776, TASKS 6.17): fewer early in a session, more later.
            Pacing.PaceEssences(loot, killer, random);
            // A story creature with changed health / damage drops nothing (P6429, TASKS 2.14).
            if (c.StrengthChanged)
                loot.Clear();
            if (loot.Count > 0)
                LootPinatas.SpawnBag(killer, c.Position + new Vector3(0f, 0.5f, 0f), loot);
            if (Achievements.IsFungus(c.Kind.Name))
                FungusDiedNear(c, ViewersOf(c));
            else
            {
                Achievements.Killed(killer, c.Kind.Name);
                DailyGoals.Killed(killer, c.Kind.Name);
                // 13 Apr 2016 (P4559): combat dailies count for everyone fighting the creature (TASKS 6.55).
                // Everyone fighting = every player in its damage table (Threat: everyone who hurt it since it last calmed
                // down, the same table that picks its target, P3651), still connected and on its landscape; each counts
                // the kill with their own held weapon's affinity (DailyGoals.Killed). Only the dailies: the note names
                // no other goal, so achievements' kill objectives stay with the killer.
                foreach (Player fighter in FightersOf(c, killer))
                    DailyGoals.Killed(fighter, c.Kind.Name);
            }
            InstancedGames.CreatureKilled(killer);
            log.Info($"{killer.CharacterName} killed a {c.Kind.Name}.");
        }

        /// <summary>
        /// The players besides <paramref name="killer"/> who fought a creature that just died: its damage table (cleared
        /// only when it calms down or respawns, so it still holds this fight), connected and on its landscape. Kill
        /// credit for P4559 (TASKS 6.55).
        /// </summary>
        private static List<Player> FightersOf(Creature c, Player killer)
        {
            List<Player> fighters;
            lock (sync)
                fighters = c.Threat.Keys.ToList();
            return fighters.Where(p => p != null && p != killer && !p.Disconnected && p.ZoneId == c.Zone).ToList();
        }

        /// <summary>
        /// Brings a dead creature back at home with full health and a new transient id, and shows it to its region's viewers.
        /// </summary>
        private static void Respawn(Creature c)
        {
            lock (sync)
            {
                c.State = State.Idle;
                c.Health = c.Kind.MaxHealth;
                c.Position = c.Home;
                // Back at its spawn point, facing its spawn heading (P4715), as the spawn packet shows it.
                c.Yaw = c.HomeYaw ?? c.Yaw;
                c.TransientId = TransientIds.Next();
                c.Threat.Clear();
                DropPath(c);
                // A fuse lit while it went off (a revenge-armour hit on the exploding fungus re-armed it: Hit sets FuseAt
                // when it is clear) or while it died would otherwise blow it up on its first step back, with nobody near
                // and loot for whoever lit it (bughunt-combat.md B5).
                c.FuseAt = default;
                c.Dud = false;
                c.FungusAgro = false;
                c.Pending = null;
            }
            if (c.Boss && c.Cavern >= 0)
                Outposts.EliteBack(c.Cavern);
            foreach (Player s in ViewersOf(c))
                SendSpawn(s, c);
        }

        private static List<(uint, uint)> RollLoot(Kind kind)
        {
            var loot = new List<(uint, uint)>();
            foreach (ContentTables.LootRange row in ContentTables.KillLoot(kind.LootKey))
            {
                uint lo = Math.Min(row.Min, row.Max), hi = Math.Max(row.Min, row.Max);
                uint count = (uint)random.Next((int)lo, (int)hi + 1);
                if (count > 0)
                    loot.Add((row.Item, count));
            }
            return loot;
        }

        /// <summary>
        /// A creature's attack (or a hazard's blast) lands on another creature: the damage (±15 %, less while the
        /// attacker Rots or is Weakened, more on a Tormented victim), the same hit points update (UpdateHitpoints 0x03 and
        /// the Life resource) and hit reaction ("Ouch") as a player's hit, an <paramref name="impact"/> effect when given.
        /// An idle victim fights back. At 0 it dies with no killer: no loot (P4719) and its spawner's "dies" Links run
        /// with nobody as the triggering player.
        /// </summary>
        private static void HurtCreature(Creature attacker, Creature victim, uint damage, uint impact = 0)
        {
            if (victim.Kind.Style is Behaviour.Dummy or Behaviour.Exploder || Shielded(victim))
                return;
            uint dealt = (uint)(damage * (0.85 + random.NextDouble() * 0.3) * Combat.Statuses.DealtFactor(attacker.Guid)
                * Combat.Statuses.TakenFactor(victim.Guid));
            if (dealt == 0)
                return;
            bool died, engaged = false;
            lock (sync)
            {
                if (victim.State == State.Dead)
                    return;
                victim.Health = dealt >= victim.Health ? 0 : victim.Health - dealt;
                died = victim.Health == 0;
                if (!died && victim.State != State.Chase && victim.State != State.Flee && victim.Tactics != TacticsNothing
                    && victim.Kind.Damage > 0 && attacker.Kind.Style != Behaviour.Exploder && Hostile(victim, attacker))
                {
                    victim.State = State.Chase;
                    victim.Foe = attacker;
                    victim.Target = null;
                    victim.Anchor = AnchorOf(victim);
                    engaged = true;
                }
            }
            if (impact != 0)
                HitEffects.PlayOn(victim.Guid, impact, ViewersOf(victim));
            SendHitpoints(victim, dealt);
            if (died)
            {
                Kill(victim, null);
                return;
            }
            PlayAnim(victim, AnimOuch, attacker.Position);
            if (engaged && victim.Story)
                StoryTools.CreatureCombat(victim.Guid, true);
        }

        /// <summary>
        /// How long a creature stays dead. Outpost creatures (a cavern with an Outpost): 8-10 minutes at random, its Elite
        /// 15 (dev, 4 May 2016, "[Feedback] Chaos Caverns + Outposts", P5193 / P5195 / P5197: 8-10 minutes for every
        /// non-elite outpost creature, 15 for elites); everyone else
        /// <see cref="RespawnTime"/>.
        /// </summary>
        private static TimeSpan RespawnDelay(Creature c)
        {
            if (c.Cavern < 0 || !Outposts.HasOutpost(c.Cavern))
                return RespawnTime;
            return c.Boss ? TimeSpan.FromMinutes(15) : TimeSpan.FromSeconds(480 + random.Next(121));
        }

        private static void RemoveFromRegion(Creature c)
        {
            lock (sync)
            {
                if (regions.TryGetValue(c.RegionKey, out Creature[] members))
                    regions[c.RegionKey] = members.Where(m => m != c).ToArray();
            }
        }
    }
}

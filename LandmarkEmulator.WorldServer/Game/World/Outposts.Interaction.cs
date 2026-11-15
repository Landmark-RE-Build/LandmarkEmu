// Outposts.Interaction.cs: part of the partial class Outposts (main file: Outposts.cs).
//
// Using an outpost: prop guids, the Lost Chest (shared loot in range, respawn) and the Lost Crystal (channel,
// interrupt, loot), and the crystal lockout values the client shows. The lockout time and epoch (initialised) stay in
// the main file.

namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class Outposts
    {
        // ---- Interaction ---------------------------------------------------------------------------------------------

        private static Outpost ByGuid(ulong guid) =>
            EntityGuids.IsOutpost(guid) ? byIndex.GetValueOrDefault((int)((guid >> 16) & 0xFFFF)) : null;

        public static bool IsChest(ulong guid) => ByGuid(guid) is Outpost o && o.Chest.Guid == guid;
        public static bool IsCrystal(ulong guid) => ByGuid(guid) is Outpost o && o.Crystal.Guid == guid;
        public static bool Usable(ulong guid) => IsChest(guid) || IsCrystal(guid);

        public static bool SendFull(Player session, ulong guid)
        {
            if (ByGuid(guid) is not Outpost o)
                return false;
            PlayerUpdateAddLightweightProp p = o.Chest.Guid == guid ? o.Chest : o.Crystal.Guid == guid ? o.Crystal
                : o.Props.FirstOrDefault(x => x.Guid == guid);
            if (p == null)
                return false;
            session.Send(new PlayerUpdateLightweightToFullProp { TransientId = p.TransientId });
            return true;
        }

        /// <summary>
        /// A Lost Chest opened: everyone within 50 m gets their own loot (wiki "Chests": everyone within 50 m gets
        /// loot, different items for each) — plenty of resources, a chance at a recipe and at High
        /// Yield Dynamite; the chest goes and comes back later.
        /// </summary>
        public static void OpenChest(Player session, ulong guid)
        {
            if (ByGuid(guid) is not Outpost o || !o.ChestReady || Health.IsDead(session))
                return;
            o.ChestReady = false;
            o.ChestBack = GameClock.UtcNow + ChestRespawn;
            List<Player> viewers = Viewers(o);
            HitEffects.PlayOn(o.Chest.Guid, ChestOpen, viewers);
            Vector3 at = new(o.Chest.Position.X, o.Chest.Position.Y, o.Chest.Position.Z);
            ContentTables.ChestTable table = ContentTables.LostChestTable();
            uint[] resources = table.ResourcePool is { Length: > 0 } ? table.ResourcePool
                : new uint[] { 34, 35, 36, 37, 39, 51, 56, 57, 58, 2000, 2001, 2002, 46 };
            int rolls = table.ResourceRolls > 0 ? table.ResourceRolls : 4;
            uint rMin = table.ResourceMin != 0 ? table.ResourceMin : 10u;
            uint rMax = table.ResourceMax != 0 ? table.ResourceMax : 30u;
            if (rMin > rMax)
                (rMin, rMax) = (rMax, rMin);
            foreach (Player p in PlayerManager.Snapshot().Where(p => p.ZoneId == o.Zone && Vector3.Distance(p.Position, at) <= ChestShareRange))
            {
                var loot = new List<(uint, uint)>();
                for (int i = 0; i < rolls; i++)
                    loot.Add((resources[random.Next(resources.Length)], (uint)random.Next((int)rMin, (int)rMax + 1)));
                if (random.NextDouble() < table.RecipeChance
                    && RecipeBook.RandomUnknownRecipeItem(p, random) is uint recipe and not 0)
                    loot.Add((recipe, 1));
                if (random.NextDouble() < table.DynamiteChance)
                    loot.Add((table.DynamiteItem != 0 ? table.DynamiteItem : 511u, 1));
                ContentTables.AddChanceExtras(loot, table.Extras, random);
                // Essences on each player's session curve (P4776, TASKS 6.17).
                Pacing.PaceEssences(loot, p, random);
                LootPinatas.SpawnBag(p, at + new Vector3(0f, 0.6f, 0f), loot);
            }
            foreach (Player s in viewers)
                s.Send(EntityPackets.Remove(o.Chest.Guid));
            log.Info($"{session.CharacterName} opened the Lost Chest of {o.Name}.");
        }

        /// <summary>
        /// Using a Lost Crystal: only once the outpost's Elite is dead, never in combat; a 10 s channel that a hit cancels
        /// (13 Apr 2016, P3529: a 10 second channel at the crystal; the wiki says several seconds).
        /// </summary>
        public static void UseCrystal(Player session, ulong guid)
        {
            if (ByGuid(guid) is not Outpost o || Health.IsDead(session))
                return;
            if (!o.EliteDead)
            {
                Chat.System(session, "The Lost Crystal is dormant. Defeat the outpost's Elite to wake it.");
                return;
            }
            if (Health.HurtWithin(session, InCombatFor))
            {
                Chat.System(session, "You can't use the Lost Crystal while in combat.");
                return;
            }
            lock (sync)
                channels[session] = (o, GameClock.UtcNow + ChannelTime);
            FirstTimeEvents.Trigger(session, FirstTimeEvents.LostCrystal);
            HitEffects.PlayOn(session.PlayerGuid, ChannelEffect, Viewers(o));
            Chat.System(session, "You channel the Lost Crystal...");
        }

        /// <summary>A hit cancels a crystal channel (wiki: an attack breaks the channel).</summary>
        public static void Interrupt(Player session)
        {
            bool had;
            lock (sync)
                had = channels.Remove(session);
            if (had)
                Chat.System(session, "Your channel was interrupted.");
        }

        private static void CompleteChannels(DateTime now)
        {
            List<(Player Session, Outpost Outpost)> done;
            lock (sync)
            {
                done = channels.Where(c => now >= c.Value.Until).Select(c => (c.Key, c.Value.Outpost)).ToList();
                foreach ((Player s, _) in done)
                    channels.Remove(s);
            }
            foreach ((Player session, Outpost o) in done)
            {
                // Loot lockout (dev, 4 May 2016, P5180 / P5181: per Lost Crystal, using it during the lockout only
                // offers the teleport, with no second reward; 15 Jun, P5829: the lockout made much longer).
                // The refusal (L10): StringHashToValue CaveRewards.TooSoonToUse = 574500 "You've recently bonded with a
                // Lost Crystal in this Chaos Cavern. Use the Travel menu to start a new underground adventure!" (text in
                // both 0.589 and 0.695). The client never reads that key (its oaat hash 0x479250ed and the id are in no
                // client code): it is a server value, shown with the client's own system line (PacketShowSystemMessage,
                // SystemMessages) [P text and key; I when: here, with the trip offer the 4 May 2016 post describes].
                if (LockedOut(session, o))
                {
                    SystemMessages.Show(session, TooSoonToUseText);
                    SendNextCaveOffer(session);
                    log.Info($"{session.CharacterName} used the Lost Crystal of {o.Name} while locked out: the trip only.");
                    continue;
                }
                LockOut(session, o);
                // Loot (wiki "Lost Crystals": a good chance of 1 or 2 recipes, plus Cozy Campfires, essences and
                // Lumens), the discovery fanfare, then the offer of another cavern. Rates: ContentTables lost-crystal.json.
                ContentTables.CrystalTable xt = ContentTables.CrystalLootTable();
                var loot = new List<(uint, uint)>();
                int recipes = random.NextDouble() < xt.RecipeChance
                    ? 1 + (random.NextDouble() < xt.SecondRecipeChance ? 1 : 0) : 0;
                for (int i = 0; i < recipes; i++)
                    if (RecipeBook.RandomUnknownRecipeItem(session, random) is uint recipe and not 0)
                        loot.Add((recipe, 1));
                if (random.NextDouble() < xt.CampfireChance)
                    loot.Add((xt.CampfireItem, 1));
                uint[] essences = xt.AffinityEssences is { Length: > 0 } ? xt.AffinityEssences
                    : new uint[] { 1587, 1588, 1589, 1590, 1591, 1592, 1593 };
                uint aMin = Math.Min(xt.AffinityMin, xt.AffinityMax), aMax = Math.Max(xt.AffinityMin, xt.AffinityMax);
                loot.Add((essences[random.Next(essences.Length)], (uint)random.Next((int)aMin, (int)aMax + 1)));
                uint advMin = Math.Min(xt.AdventureMin, xt.AdventureMax), advMax = Math.Max(xt.AdventureMin, xt.AdventureMax);
                loot.Add((Gathering.AdventureEssence, (uint)random.Next((int)advMin, (int)advMax + 1)));
                uint lMin = Math.Min(xt.LumenMin, xt.LumenMax), lMax = Math.Max(xt.LumenMin, xt.LumenMax);
                loot.Add((1579, (uint)random.Next((int)lMin, (int)lMax + 1)));
                if (RareDrops.Hat(random) is uint hat and not 0)
                    loot.Add((hat, 1));                       // P6505: hat unlockers from outposts
                if (RareDrops.OutpostSeasonal(random) is uint outfit and not 0)
                    loot.Add((outfit, 1));                    // P6506 / P6566 / P6567: seasonal outfits (LANDMARK_SEASON, off by default)
                Vector3 at = new(o.Crystal.Position.X, o.Crystal.Position.Y, o.Crystal.Position.Z);
                // Essences on the session curve (P4776, TASKS 6.17).
                Pacing.PaceEssences(loot, session, random);
                LootPinatas.SpawnBag(session, at + new Vector3(0f, 1f, 0f), loot);
                HitEffects.PlayOn(session.PlayerGuid, DiscoveryFanfare, Viewers(o));
                SendNextCaveOffer(session);
                DailyGoals.CrystalReached(session);
                log.Info($"{session.CharacterName} used the Lost Crystal of {o.Name}.");
            }
        }

        /// <summary>CaveRewards.TooSoonToUse (StringHashToValue.txt:68): client text 574500, the locked-out crystal's line.</summary>
        public const uint TooSoonToUseText = 574500;

        /// <summary>
        /// Lockouts are <see cref="Unlocks.CrystalLockout"/> rows: outpost index (7 bits: the low 6 in bits 26-31, the 7th
        /// in bit 25, so rows written with the old 6-bit index read the same) and the hour the lockout ends (hours since
        /// 2016, 25 bits), kept across logouts and restarts. 81 outposts since every Chaos Cavern has one (TASKS 6.8).
        /// </summary>
        private static uint LockoutValue(int outpost, DateTime until)
            => ((uint)(outpost & 0x3F) << 26) | ((uint)((outpost >> 6) & 1) << 25)
                | ((uint)Math.Ceiling((until - LockoutEpoch).TotalHours) & LockoutHours);

        private const uint LockoutHours = 0x1FFFFFF;

        private static int LockoutOutpost(uint value) => (int)(value >> 26) | (int)((value >> 25) & 1) << 6;

        /// <summary>
        /// The other landscapes' outposts (index ≥ <see cref="PerLandscape"/>, F2) lock out in their own rows,
        /// <see cref="Unlocks.CrystalLockoutWide"/>: the index in the top 12 bits and the end hour (hours since 2016) in the
        /// low 20 (to 2135), so the home continent's rows (kind 21) stay exactly as they were.
        /// </summary>
        private const int WideIndexShift = 20;
        private const uint WideHours = (1u << WideIndexShift) - 1;

        private static uint WideLockoutValue(int outpost, DateTime until)
            => ((uint)outpost << WideIndexShift) | ((uint)Math.Ceiling((until - LockoutEpoch).TotalHours) & WideHours);

        private static bool LockedOut(Player session, Outpost o)
        {
            uint now = (uint)(GameClock.UtcNow - LockoutEpoch).TotalHours;
            if (o.Index >= PerLandscape)
                return Unlocks.Values(session.PlayerGuid, Unlocks.CrystalLockoutWide)
                    .Any(v => (int)(v >> WideIndexShift) == o.Index && (v & WideHours) > now);
            return Unlocks.Values(session.PlayerGuid, Unlocks.CrystalLockout)
                .Any(v => LockoutOutpost(v) == o.Index && (v & LockoutHours) > now);
        }

        private static void LockOut(Player session, Outpost o)
        {
            uint now = (uint)(GameClock.UtcNow - LockoutEpoch).TotalHours;
            if (o.Index >= PerLandscape)
            {
                var others = Unlocks.Values(session.PlayerGuid, Unlocks.CrystalLockoutWide)
                    .Where(v => (int)(v >> WideIndexShift) != o.Index && (v & WideHours) > now);
                Unlocks.Replace(session, Unlocks.CrystalLockoutWide, others.Append(WideLockoutValue(o.Index, GameClock.UtcNow + LockoutTime)));
                return;
            }
            // Keep the other crystals' lockouts that still run; replace this one's.
            var keep = Unlocks.Values(session.PlayerGuid, Unlocks.CrystalLockout)
                .Where(v => LockoutOutpost(v) != o.Index && (v & LockoutHours) > now);
            Unlocks.Replace(session, Unlocks.CrystalLockout, keep.Append(LockoutValue(o.Index, GameClock.UtcNow + LockoutTime)));
        }
    }
}

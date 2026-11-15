// StoryTools.PlayMode.cs: part of the partial class StoryTools (main file: StoryTools.cs).
//
// Play Mode of a build site: starting and stopping its story props, the site of a prop, Linking Area shapes (trigger
// volumes, the destruction cylinder), the settings the run reads (timer, dice, damage, Respawn Point), the game hour
// and the Edit to Play announcement.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class StoryTools
    {
        private const float AreaRadius = 4f;

        /// <summary>
        /// Inside a Linking Area. One made with the Area Tool is a trigger volume (AreaDefinition, TASKS 2.33): inside
        /// any of its shapes — the box the player drew and later moved / scaled / turned through its prop (centre =
        /// prop position, size = prop scale per axis, the prop's rotation; <see cref="AreaDefinitions.BoxesOf"/>, read
        /// live so an edit counts at once). A Linking Area without an area (placed before areas were kept, or copied in a
        /// design) keeps the old shape: within its radius (× scale) across the ground and 1.5 × that up or down (a plain
        /// sphere missed creatures walking on ground a few metres below where the area was placed).
        /// </summary>
        private static bool InArea(Running area, System.Numerics.Vector3 at)
        {
            if (AreaDefinitions.BoxesOf(area.Guid) is { Length: > 0 } boxes)
            {
                foreach (AreaDefinitions.Box box in boxes)
                    if (box.Contains(at))
                        return true;
                return false;
            }
            float radius = AreaRadius * area.Scale;
            float dx = at.X - area.Position.X, dz = at.Z - area.Position.Z;
            return dx * dx + dz * dz <= radius * radius && Math.Abs(at.Y - area.Position.Y) <= radius * AreaHalfHeight;
        }

        /// <summary>
        /// A Linking Area as the upright cylinder the terrain destruction layer takes (<see cref="VoxelDestruction"/>):
        /// the old radius shape as it is; for an Area Tool box (first shape) the cylinder around it — radius = half the
        /// box's ground diagonal, so any turn about the vertical stays covered, half height = half the box height
        /// (a box tilted on its side is only approximated). A box test in the destruction layer would be exact.
        /// </summary>
        private static (System.Numerics.Vector3 Centre, float Radius, float HalfHeight) AreaCylinder(ulong guid, System.Numerics.Vector3 position, float scale)
        {
            if (AreaDefinitions.BoxesOf(guid) is { Length: > 0 } boxes)
            {
                AreaDefinitions.Box b = boxes[0];
                return (b.Centre, MathF.Sqrt(b.Half.X * b.Half.X + b.Half.Z * b.Half.Z), b.Half.Y);
            }
            return (position, AreaRadius * scale, AreaRadius * scale * AreaHalfHeight);
        }

        /// <summary>A Linking Area's half height as a multiple of its radius (<see cref="InArea"/>).</summary>
        private const float AreaHalfHeight = 1.5f;

        /// <summary>
        /// The Linking Areas of a site in Play Mode whose "Allow Voxel Destruction" (row 102,
        /// <see cref="PropSettings.AreaVoxelPermission"/>) is not "Site-wide setting": (centre, radius, half height — local
        /// metres, the <see cref="InArea"/> cylinder — and the choice: <see cref="PropSettings.AreaDestructionAllowed"/> or
        /// <see cref="PropSettings.AreaDestructionBlocked"/>). Empty when the site is not playing. Read by
        /// <see cref="VoxelDestruction"/> before a destruction (outside its terrain lock).
        /// </summary>
        public static List<(System.Numerics.Vector3 Centre, float Radius, float HalfHeight, uint Rule)> DestructionAreas(ulong claimId)
        {
            List<(ulong Guid, System.Numerics.Vector3 Position, float Scale)> areas;
            lock (sync)
            {
                if (!sites.TryGetValue(claimId, out Site site))
                    return new();
                areas = site.Props.Values.Where(r => r.PropId == LinkingAreaProp).Select(r => (r.Guid, r.Position, r.Scale)).ToList();
            }
            var result = new List<(System.Numerics.Vector3, float, float, uint)>();
            foreach ((ulong guid, System.Numerics.Vector3 position, float scale) in areas)
            {
                uint rule = PropSettings.Choice(guid, PropSettings.AreaVoxelPermission);
                if (rule == PropSettings.AreaDestructionSiteWide)
                    continue;
                (System.Numerics.Vector3 centre, float radius, float halfHeight) = AreaCylinder(guid, position, scale);
                result.Add((centre, radius, halfHeight, rule));
            }
            return result;
        }

        // Settings from the props' settings windows (PropSettings; EditableProperties defaults: timer 60 s without
        // restart, dice 50/50, damage 50 %, spawner respawn after 30 s).
        private static TimeSpan TimerLength(Running r) => TimeSpan.FromSeconds(Math.Max(1f, PropSettings.Get(r.Guid, PropSettings.TimerDuration)));

        private static float DiceOdds(Running r)
        {
            // "Odds of Winning" in percent (TASKS 2.30); a weight B saved before is ignored.
            return Math.Clamp(PropSettings.Get(r.Guid, PropSettings.DiceWeightA), 0f, 100f) / 100f;
        }

        /// <summary>
        /// The amount (% of max health) of the Damage Node that set the chain off ("Damage Amount", row 30; its default 50
        /// when no node did), and whether it heals instead ("Heal Instead", row 32).
        /// </summary>
        private static (float Percent, bool Heal) DamageOf(Context ctx)
            => (PropSettings.Get(ctx.DamageNode, PropSettings.DamageValue),
                ctx.DamageNode != 0 && PropSettings.Get(ctx.DamageNode, PropSettings.DamageHeals) != 0);

        /// <summary>A Damage Node's share of a story creature's health, as damage or healing. Creatures it kills drop nothing (P5768).</summary>
        private static void HurtCreature(ulong creature, Context ctx)
        {
            (float percent, bool heal) = DamageOf(ctx);
            if (heal)
                Creatures.HealStory(creature, percent);
            else
                Creatures.DamageStory(creature, percent);
        }

        /// <summary>A Damage Node's share of a player's maximum health, as damage or healing.</summary>
        private static void HurtPlayer(Player player, Context ctx)
        {
            (float percent, bool heal) = DamageOf(ctx);
            uint amount = (uint)Math.Ceiling(Health.Max(player) * percent / 100f);
            if (amount == 0)
                return;
            if (heal)
                Health.Heal(player, amount);
            else
                Health.Damage(player, amount);
            log.Info($"Story damage: {player.CharacterName} {(heal ? "+" : "−")}{percent:0} %.");
        }

        /// <summary>The site's story creatures inside a Linking Area.</summary>
        private static List<ulong> CreaturesIn(Site site, Running area)
            => site.Props.Values.Where(s => s.Creature != 0 && Creatures.StoryPosition(s.Creature) is System.Numerics.Vector3 at && InArea(area, at))
                .Select(s => s.Creature).ToList();

        /// <summary>
        /// A Respawn Point's "Enabled" box (row 103, default 1). The default is spelled out here rather than read from
        /// EditableProperties so that a data set without row 103 (0.589's) does not start every point disabled.
        /// </summary>
        private static bool RespawnPointEnabledSetting(ulong guid)
            => !PropSettings.TryGetSaved(guid, PropSettings.RespawnPointEnabled, out float v) || v != 0f;

        /// <summary>
        /// The world's game hour (0-23): the shared day/night clock everyone sees (<see cref="WorldClock"/>), not a
        /// site's own custom time (P6165: Server Time Nodes use game time).
        /// </summary>
        private static int GameHour() => Math.Clamp((int)(WorldClock.SecondsOfDay / 3600), 0, 23);

        /// <summary>
        /// Play Mode switched on or off for a site (Claims.SetPlayMode). On: the site's linkable props start (lights keep
        /// how they look, spawners spawn their creature). Off: creatures go away, lights go back to how they were built.
        /// </summary>
        public static void PlayModeChanged(ClaimModel claim, bool on)
        {
            EnsureLoaded();
            Stop(claim.Id);
            if (!on)
                return;
            var site = new Site { ClaimId = claim.Id, Zone = claim.ZoneId, LastHour = GameHour() };
            foreach (var p in Props.PlacedAll(null).Where(p => p.Zone == claim.ZoneId && Claims.ClaimAt(p.Zone, p.Position) == claim.Id))
            {
                // Story props, and any other prop with a click Link of its own (P6432).
                Kind kind = KindOf(p.PropId) ?? (HasClickLink(p.Guid) ? clickOnlyKind : null);
                if (kind == null)
                    continue;
                Props.PlacedProp placed = Props.Find(p.Guid);
                site.Props[p.Guid] = new Running
                {
                    Guid = p.Guid,
                    PropId = p.PropId,
                    Kind = kind,
                    Position = p.Position,
                    Scale = placed?.Spawn.Scale.X ?? 1f,
                    Name = SpawnerName(p.PropId),
                    CustomName = placed?.CustomName ?? "",
                    // Lights start as built (lit unless switched off); moving props start shut.
                    On = placed != null && !placed.Disabled && PropAnimations.SetFor(p.PropId) == 0,
                    TimerLeft = TimeSpan.FromSeconds(PropSettings.Get(p.Guid, PropSettings.TimerDuration)),
                    Max = Math.Clamp((int)PropSettings.Get(p.Guid, CounterMax), 0, 99),
                    // Respawn Points start as their "Enabled" box says (before the site is published, so a Flee at this
                    // moment already sees it). Its enabled / disabled look (P6178, AnimationSelection 848 / 849) follows
                    // the Edit Mode box only: in Play Mode the point is hidden (Props.PlayModeVisibility.cs).
                    Enabled = p.PropId == RespawnPointProp && RespawnPointEnabledSetting(p.Guid)
                };
            }
            lock (sync)
                sites[claim.Id] = site;
            // Counting Nodes / Scoreboards start at their Starting Count (shown on the disc, 0.695).
            foreach (Running r in site.Props.Values.Where(r => r.PropId is CountingNodeProp or ScoreboardProp))
            {
                r.Count = Math.Clamp((int)PropSettings.Get(r.Guid, CounterCurrent), 0, r.Max);
                QueueState(site, r, CounterCurrent, (uint)r.Count);
            }
            // Logic Filters start with both lights off.
            foreach (Running r in site.Props.Values.Where(r => r.PropId == LogicFilterProp))
            {
                QueueState(site, r, LogicGateA, 0);
                QueueState(site, r, LogicGateB, 0);
            }
            log.Info($"Site {claim.Id} is in Play Mode: {site.Props.Count} story prop(s).");
            FlagClickable(site);
            // Spawners with "Spawn Automatically" (row 9) spawn now; the others wait for a Link (TASKS 2.29).
            foreach (Running r in site.Props.Values.Where(r => r.Kind == spawnerKind
                && PropSettings.Get(r.Guid, PropSettings.SpawnAutomatically) != 0).ToList())
                Spawn(site, r, 0);
        }

        private static void Stop(ulong claimId)
        {
            Site site;
            lock (sync)
                if (!sites.Remove(claimId, out site))
                    return;
            lock (sync)
                clickLinked.ExceptWith(site.Props.Keys);
            foreach (Running r in site.Props.Values)
            {
                if (r.Creature != 0)
                    Creatures.DespawnStory(r.Creature);
                if (r.PropId == LogicFilterProp && (r.Cog1 || r.Cog2))
                {
                    QueueState(site, r, LogicGateA, 0);   // lights off again in Edit Mode
                    QueueState(site, r, LogicGateB, 0);
                }
                // Counters show their Edit value again (§6.7: "On leaving Play Mode send the Edit values"). A reset's
                // restart queues its Play-start count right after; the flush sends only the last value per prop.
                if (r.PropId is CountingNodeProp or ScoreboardProp && (uint)r.Count != EditCount(r.Guid))
                    QueueState(site, r, CounterCurrent, EditCount(r.Guid));
                // Lights back to how they were built; doors shut.
                Props.PlacedProp placed = Props.Find(r.Guid);
                if (PropAnimations.SetFor(r.PropId) != 0)
                {
                    if (r.On)
                        ShowOn(site, r, false);
                }
                else if (r.Kind.Toggle && placed != null && r.On == placed.Disabled)
                    ShowOn(site, r, !placed.Disabled);
            }
            // Questions asked on this site take no more answers (§6.8 "clear question indicators"; a reset starts the
            // story again, so its old questions are gone too). The client's Yes / No indicator has no known server-side
            // close; an answer to it is ignored (DialogResponse: unknown id).
            lock (sync)
                foreach (ulong id in questions.Where(q => q.Value.ClaimId == claimId).Select(q => q.Key).ToList())
                    questions.Remove(id);
            log.Info($"Site {claimId} left Play Mode.");
        }

        private static Site SiteOf(ulong prop)
        {
            lock (sync)
                return sites.Values.FirstOrDefault(s => s.Props.ContainsKey(prop));
        }

        /// <summary>
        /// The owner (or an Ultimate Power builder) switched a site from Edit to Play Mode (Claims.SetAdventureStatus):
        /// "The story on this Build Site has been saved!" (577105) to the players on the site, the same way the Reset
        /// Node's "…has been reset!" (577089) is sent (ChatPacketFromStringId through Emotes.ShowLine, speaker 0).
        /// [P text / key]: CodeStringMappings rows 102 / 103 pair Claim.StoryReset.Message^577089 with
        /// Claim.StorySaveSnapshot.Message^577105, both texts in text_589 and text_695; P5276 (11 May 2016): "When you
        /// enter Play Mode, the current state of all props on your Build Site will be saved." [I trigger, I carrier]: the
        /// client prints neither text itself (the Claims snapshot packets 0xF9 / 0x13-0x16 are terrain snapshots whose
        /// handlers print neither), so the server sends it on Edit → Play; not on a server start (RestoreModes) or an
        /// Adventure round's restart. trace/0695/agent-leads3-c.md L22.
        /// </summary>
        public static void AnnounceSaved(ClaimModel claim)
        {
            List<Player> players = PlayerManager.InZone(claim.ZoneId)
                .Where(p => Claims.ClaimAt(p.ZoneId, p.Position) == claim.Id).ToList();
            if (players.Count > 0)
                Emotes.ShowLine(players, 0, StorySavedText);
        }
    }
}

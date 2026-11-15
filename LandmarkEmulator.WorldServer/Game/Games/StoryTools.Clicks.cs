// StoryTools.Clicks.cs: part of the partial class StoryTools (main file: StoryTools.cs).
//
// Clicking: which props are clickable or click-linked, flagging them interactable for the players in the zone, Lock
// Links, reward chest clicks and loot, and clicks on props and story creatures.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class StoryTools
    {
        /// <summary>Whether a placed prop has a "When a Luminary clicks this object..." Link of its own.</summary>
        private static bool HasClickLink(ulong guid)
        {
            EnsureLoaded();
            lock (sync)
                return bindings.Any(b => b.SourceId == guid && b.EventId == ClickedEvent);
        }

        /// <summary>Switches (and levers) can be clicked; only in Play Mode do they do anything.</summary>
        public static bool IsClickable(uint propId) => KindOf(propId) is Kind k && k.Events.Contains(ClickedEvent);

        /// <summary>
        /// Any other prop is usable (the interact cursor, InteractRequest) only while its site is in Play Mode and it has a
        /// click Link: so fences and decorations don't all show the cursor. Ours (inferred; plan-storytools-next.md Spec 12).
        /// </summary>
        public static bool IsClickLinked(ulong guid)
        {
            lock (sync)
                return clickLinked.Contains(guid);
        }

        /// <summary>Flags a site's click-linked props as interactable for the players in the zone (Play start, new Link).</summary>
        private static void FlagClickable(Site site, ulong only = 0)
        {
            var flagging = new DynamicInteractionFlagging();
            foreach (Running r in site.Props.Values)
                if (r.Kind == clickOnlyKind && (only == 0 || r.Guid == only))
                    flagging.Guids.Add(r.Guid);
            lock (sync)
                clickLinked.UnionWith(flagging.Guids);
            if (flagging.Guids.Count == 0)
                return;
            // Each player gets the props streamed to them (Props.Stream.cs); a prop streamed later is flagged with its
            // spawn (Props.SendSpawns: IsClickLinked).
            foreach (Player viewer in PlayerManager.InZone(site.Zone))
            {
                var theirs = new DynamicInteractionFlagging();
                theirs.Guids.AddRange(flagging.Guids.Where(g => Props.Streams(viewer, g)));
                if (theirs.Guids.Count > 0)
                    viewer.EnqueueMessage(theirs);
            }
        }

        /// <summary>
        /// Whether a prop is locked by a Lock Link in its running site (Play Mode only; false otherwise). Reward chests
        /// refuse clicks while locked (<see cref="RewardChests.Click"/>).
        /// </summary>
        public static bool IsLocked(ulong guid)
        {
            Site site = SiteOf(guid);
            return site != null && site.Props.TryGetValue(guid, out Running r) && r.Locked;
        }

        /// <summary>A clicked reward chest's own "When a Luminary clicks this object..." Links (P6432), when its site runs.</summary>
        public static void FireClickLinks(Player session, ulong guid)
        {
            Site site = SiteOf(guid);
            if (site != null && site.Props.TryGetValue(guid, out Running r))
                Fire(site, r, ClickedEvent, new Context(session, 0), 0);
        }

        /// <summary>A reward chest was looted by a click: its "When this chest is looted..." Links run, the clicker triggering.</summary>
        public static void ChestLooted(Player session, ulong guid)
        {
            Site site = SiteOf(guid);
            if (site != null && site.Props.TryGetValue(guid, out Running r))
                Fire(site, r, RewardChests.LootedEvent, new Context(session, 0), 0);
        }

        /// <summary>
        /// A player clicked a prop (Command InteractRequest). Its click Links run; a switch also flips (its on / off
        /// events). A reward chest is looted (<see cref="RewardChests.Click"/>; also reached so from dev "storyclick").
        /// </summary>
        public static bool Click(Player session, ulong guid)
        {
            if (RewardChests.IsRewardChest(guid))
                return RewardChests.Click(session, guid);
            Props.PlacedProp placed = Props.Find(guid);
            if (placed == null || !(IsClickable(placed.PropId) || HasClickLink(guid)))
                return false;
            Site site = SiteOf(guid);
            if (site == null || !site.Props.TryGetValue(guid, out Running r))
            {
                Chat.System(session, "Nothing happens. (The build site is not in Play Mode.)");
                return true;
            }
            var ctx = new Context(session, 0);
            Fire(site, r, ClickedEvent, ctx, 0);
            if (r.Kind.Toggle)
                SetOn(site, r, !r.On, ctx, 0);
            log.Info($"{session.CharacterName} clicked {r.Kind.Name} 0x{guid:X} ({(r.On ? "on" : "off")}).");
            return true;
        }

        /// <summary>
        /// A player clicked a story creature: its spawner's "When a Luminary clicks this creature..." Links run, with the
        /// player as the one who set them off (Focus Nodes, Travel Points and the like act on them / the creature).
        /// </summary>
        public static bool ClickCreature(Player session, ulong creature)
        {
            if (creature == 0)
                return false;
            Site site;
            Running spawner;
            lock (sync)
            {
                site = sites.Values.FirstOrDefault(s => s.Props.Values.Any(r => creature != 0 && r.Creature == creature));
                spawner = site?.Props.Values.First(r => creature != 0 && r.Creature == creature);
            }
            if (spawner == null)
                return false;
            // Enemies are too busy fighting to be interacted with (P5305).
            if (!Creatures.IsInteractable(creature))
                return true;
            Fire(site, spawner, CreatureClicked, new Context(session, creature), 0);
            log.Info($"{session.CharacterName} clicked story creature 0x{creature:X} ({spawner.Kind.Name}).");
            return true;
        }

        /// <summary>Whether a story creature's spawner has a "When a Luminary clicks this creature..." Link.</summary>
        public static bool CreatureHasClickLink(ulong creature)
        {
            ulong spawner;
            lock (sync)
                spawner = sites.Values.SelectMany(s => s.Props.Values).FirstOrDefault(r => creature != 0 && r.Creature == creature)?.Guid ?? 0;
            return spawner != 0 && LinksFrom(spawner, CreatureClicked).Count > 0;
        }
    }
}

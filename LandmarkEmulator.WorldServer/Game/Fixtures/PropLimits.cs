namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    /// <summary>
    /// A build site's prop category limits as the Build Mode widget shows them ("12/50 Chests", BuildModeWidget.as reads
    /// data source ClaimDialogs.PropLimits: CurrentCount / MaxCount / Name). The client keeps them per site (claim record
    /// +0x388) from ClaimsBase sub 0x61 UpdatePropCategoryCount (<see cref="ClaimsUpdatePropLimits"/>, where the layout
    /// and the client's numbers are). The one limited category known for launch is storage: at most 50 chests per build site (update notes,
    /// 21 March 2016; PropCategory 93 "Chests", text 573121); placing past it is refused with the client's own chest-limit
    /// error (<see cref="Props"/>).
    /// <para>
    /// Sent when a player walks onto a site (once per site entered) and to everyone on a site when its chest count
    /// changes — nothing while the count stays the same.
    /// </para>
    /// </summary>
    public static partial class PropLimits
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        private const uint ChestsName = 573121;

        private static readonly object sync = new();
        /// <summary>The site each player was last seen on (null: open land).</summary>
        private static readonly Dictionary<Player, ulong?> siteOf = new();

        /// <summary>Player moved: entering a site sends its counts.</summary>
        public static void Moved(Player session, Vector3 position)
        {
            ulong? site = Claims.ClaimAt(session.ZoneId, position);
            lock (sync)
            {
                if (siteOf.TryGetValue(session, out ulong? last) && last == site)
                    return;
                siteOf[session] = site;
            }
            if (site is ulong id)
                Send(session, id);
        }

        /// <summary>A chest or creature spawner was placed or picked up at a point: everyone on that site gets the new counts.</summary>
        public static void Changed(uint zone, Vector3 position)
        {
            if (Claims.ClaimAt(zone, position) is not ulong site)
                return;
            List<Player> on;
            lock (sync)
                on = siteOf.Where(p => p.Value == site && p.Key.ZoneId == zone && !p.Key.Disconnected).Select(p => p.Key).ToList();
            foreach (Player session in on)
                Send(session, site);
        }

        public static void Forget(Player session)
        {
            lock (sync)
                siteOf.Remove(session);
        }

        private static void Send(Player session, ulong site)
        {
            int chests = Props.ChestsOn(session.ZoneId, site);
            // Creature spawners: 125 per site (25 May 2016, P4195-P4198), category 98 "Creatures".
            int spawners = Props.SpawnersOn(session.ZoneId, site);
            session.Send(new ClaimsUpdatePropLimits
            {
                Site = site,
                Categories =
                {
                    new ClaimsPropCategoryLimit { NameId = ChestsName, Current = (uint)chests, Max = (uint)Chests.MaxPerSite },
                    new ClaimsPropCategoryLimit { NameId = (uint)Props.CreaturesCategoryName, Current = (uint)spawners, Max = (uint)Props.MaxSpawnersPerSite }
                }
            });
            log.Debug($"{session.CharacterName}: site {site} prop limits sent (chests {chests}/{Chests.MaxPerSite}, spawners {spawners}/{Props.MaxSpawnersPerSite}).");
        }
    }
}

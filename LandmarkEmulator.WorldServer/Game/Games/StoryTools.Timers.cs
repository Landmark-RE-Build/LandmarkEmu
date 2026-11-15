// StoryTools.Timers.cs: part of the partial class StoryTools (main file: StoryTools.cs).
//
// The server tick (Timer Filters, node text expiry, spawner respawns, Linking Area enter / leave, pending story resets,
// Server Time Nodes) and the dev commands storyfire and story.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class StoryTools
    {
        /// <summary>Server tick: timers, spawner respawns, Linking Areas, pending resets.</summary>
        public static void Update()
        {
            FlushStates();
            List<Site> all;
            lock (sync)
                all = sites.Values.ToList();
            DateTime now = GameClock.UtcNow;
            int hour = GameHour();
            foreach (Site site in all)
            {
                // Server Time Nodes: once per change of the game hour (one fire per hour change, not per tick).
                if (site.LastHour != hour)
                {
                    site.LastHour = hour;
                    foreach (Running r in site.Props.Values.Where(r => r.Kind == serverTimeKind).ToList())
                        ServerTimeReached(site, r, hour);
                }
                List<Player> players = null;
                foreach (Running r in site.Props.Values.ToList())
                {
                    if (r.TimerRunning && now >= r.TimerEnds)
                    {
                        r.TimerLeft = TimerLength(r);
                        r.TimerRunning = PropSettings.Get(r.Guid, PropSettings.TimerAutoRestart) != 0;
                        if (r.TimerRunning)
                            r.TimerEnds = now + r.TimerLeft;
                        // In the chain that started it (its triggering character; TASKS 2.34).
                        Fire(site, r, TimerCompletes, r.TimerContext ?? new Context(null, 0), 0);
                    }
                    if (r.TextExpiresAt is DateTime expires && now >= expires)
                    {
                        r.TextExpiresAt = null;
                        // In the chain that showed the text: the creature that spoke is still the chain's creature.
                        Fire(site, r, NodeTextExpires, r.TextContext ?? new Context(null, 0), 0);
                        r.TextContext = null;
                    }
                    if (r.RespawnAt is DateTime at && now >= at && r.Creature == 0)
                        Spawn(site, r, 0);
                    if (r.PropId == LinkingAreaProp)
                    {
                        players ??= PlayersOn(site);
                        var inside = players.Where(p => InArea(r, p.Position)).ToHashSet();
                        foreach (Player p in inside.Except(r.Inside).ToList())
                            Fire(site, r, LuminaryEnters, new Context(p, 0), 0);
                        foreach (Player p in r.Inside.Except(inside).ToList())
                            Fire(site, r, LuminaryExits, new Context(p, 0), 0);
                        r.Inside.Clear();
                        r.Inside.UnionWith(inside);
                        // The site's story creatures: "When a creature enters / leaves this area..." (the creature is
                        // the one the Links act on, e.g. a Travel Point's "walk here").
                        var creatures = site.Props.Values.Where(s => s.Creature != 0)
                            .Select(s => (s.Creature, At: Creatures.StoryPosition(s.Creature)))
                            .Where(c => c.At is System.Numerics.Vector3 pos && InArea(r, pos))
                            .Select(c => c.Creature).ToHashSet();
                        foreach (ulong c in creatures.Except(r.CreaturesInside).ToList())
                            Fire(site, r, CreatureEnters, new Context(null, c), 0);
                        foreach (ulong c in r.CreaturesInside.Except(creatures).ToList())
                            Fire(site, r, CreatureLeaves, new Context(null, c), 0);
                        r.CreaturesInside.Clear();
                        r.CreaturesInside.UnionWith(creatures);
                    }
                }
            }
            List<ulong> resets;
            lock (sync)
            {
                resets = pendingResets.ToList();
                pendingResets.Clear();
            }
            foreach (ulong claimId in resets)
                if (Claims.Get(claimId) is ClaimModel claim)
                {
                    // A silent reset (TASKS 2.32 / 2.4): every story prop goes back to its Play-start state, which is the
                    // built state (lights as built, doors shut, Logic Filters both off, counters at their Starting Count,
                    // timers stopped, Respawn Points as their box says), shown without raising any event; story creatures
                    // despawn without loot and the "Spawn Automatically" spawners spawn again (their spawn Links run, as
                    // at Play start). Players already inside a Linking Area stay inside (no new "enters").
                    Dictionary<ulong, Player[]> inside;
                    lock (sync)
                        inside = sites.TryGetValue(claimId, out Site old)
                            ? old.Props.Values.Where(r => r.Inside.Count > 0).ToDictionary(r => r.Guid, r => r.Inside.ToArray())
                            : new();
                    PlayModeChanged(claim, false);
                    PlayModeChanged(claim, true);
                    // "The story on this Build Site has been reset!" (577089) to the players on the site: the client has no
                    // key for it anywhere (Claim.StoryReset.Message is absent from the exe and UI), so the server sends the
                    // text id as a ChatPacketFromStringId line (trace/0695/agent-leads2-b.md L22) [P text; I carrier].
                    Site resetSite;
                    lock (sync)
                        sites.TryGetValue(claimId, out resetSite);
                    if (resetSite != null)
                        Emotes.ShowLine(PlayersOn(resetSite), 0, StoryResetText);
                    lock (sync)
                        if (sites.TryGetValue(claimId, out Site fresh))
                            foreach ((ulong guid, Player[] players) in inside)
                                if (fresh.Props.TryGetValue(guid, out Running area))
                                    area.Inside.UnionWith(players);
                    log.Info($"Site {claimId}: story reset.");
                }
        }

        /// <summary>
        /// The game hour became <paramref name="hour"/>: each of the Server Time Node's listeners (1 .. Amount of
        /// Listeners, row 101) whose "Desired Time N" is this hour fires its slot — 577252 for slot 1, 577255-577259 for
        /// slots 2-6 (storytools-695.md §4.7; plan-storytools-next.md Spec 9). Game time, not the site's time (P6165).
        /// Nobody set it off: no triggering player or creature. Settings are read now, so a change in Play Mode counts
        /// from the next hour. Ours (inferred): a clock jump (dev "timeofday") past an hour skips it; the hour jumped to
        /// fires.
        /// </summary>
        private static void ServerTimeReached(Site site, Running r, int hour)
        {
            int listeners = PropSettings.ServerTimeListeners(r.Guid);
            for (int slot = 1; slot <= listeners; slot++)
            {
                if ((int)PropSettings.Get(r.Guid, PropSettings.DesiredTime(slot)) != hour)
                    continue;
                log.Info($"Server time node 0x{r.Guid:X}: server time slot {slot} ({hour}).");
                Fire(site, r, serverTimeKind.Events[slot - 1], new Context(null, 0), 0);
            }
        }

        /// <summary>Dev "storyfire guid event": raises a prop's event as if it happened.</summary>
        public static void DevFire(Player session, ulong guid, uint eventId)
        {
            Site site = SiteOf(guid);
            if (site != null && site.Props.TryGetValue(guid, out Running r))
                Fire(site, r, eventId, new Context(session, 0), 0);
            else
                Chat.System(session, "That prop isn't running (its site is not in Play Mode).");
        }

        /// <summary>Dev "story": the running state of the props on the player's site.</summary>
        public static string Describe(Player session)
        {
            ulong? claim = Claims.ClaimAt(session.ZoneId, session.Position);
            Site site = null;
            lock (sync)
                if (claim is ulong c)
                    sites.TryGetValue(c, out site);
            if (site == null)
                return $"Site {claim?.ToString() ?? "none"} is not in Play Mode.";
            return string.Join("; ", site.Props.Values.Select(r => $"{r.Kind.Name} {r.Guid:X} on={r.On} locked={r.Locked} "
                + $"cogs={r.Cog1}/{r.Cog2} timer={(r.TimerRunning ? (r.TimerEnds - GameClock.UtcNow).TotalSeconds.ToString("F0") + "s" : "stopped")} creature={r.Creature:X}"
                + (r.PropId == RespawnPointProp ? $" enabled={r.Enabled}" : "")));
        }
    }
}

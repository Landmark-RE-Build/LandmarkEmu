// Outposts.Streaming.cs: part of the partial class Outposts (main file: Outposts.cs).
//
// The world tick of the outposts (finished channels, arrivals from the worker, rotation, woken crystals, chest
// respawns) and the streaming of outpost props to the players in range, with the per-session state dropped on logout.

namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class Outposts
    {
        // ---- Streaming ---------------------------------------------------------------------------------------------

        public static void Update()
        {
            DateTime now = GameClock.UtcNow;
            CompleteChannels(now);
            TakeArrivals();
            // Outposts changing caverns (F8; off unless OutpostRotationHours is set): the worker's retire requests, and
            // once a minute whether a landscape's next rotation is due.
            RotationTick(now);
            if (now < nextStream)
                return;
            nextStream = now.AddSeconds(1);
            // A player on a landscape whose outposts aren't placed yet: its first visit queues it (background, F2).
            foreach (Player session in PlayerManager.Snapshot())
                if (!session.StreamsOnHold && Caves.HasCaverns(session.ZoneId) && !Ready(session.ZoneId))
                    Prepare(session.ZoneId);
            if (outposts.Count == 0)
                return;
            // Woken crystals whose time is up go dormant again (F5); a player channelling one finishes (CompleteChannels).
            foreach (Outpost o in outposts.Where(o => o.EliteDead && now >= o.AwakeUntil))
                o.EliteDead = false;
            foreach (Player session in PlayerManager.Snapshot())
                Stream(session, now);
            foreach (Outpost o in outposts.Where(o => !o.ChestReady && now >= o.ChestBack))
            {
                o.Chest = ChestProp(o);         // back at a new spot
                o.ChestReady = true;
                foreach (Player s in Viewers(o))
                    SendChest(s, o);
            }
        }

        private static void Stream(Player session, DateTime now)
        {
            if (session.StreamsOnHold)
                return;
            HashSet<int> have, seen;
            lock (sync)
            {
                if (!sent.TryGetValue(session, out have))
                    sent[session] = have = new HashSet<int>();
                if (!named.TryGetValue(session, out seen))
                    named[session] = seen = new HashSet<int>();
            }
            uint zone = session.ZoneId;
            // Off the landscape or out of range: dropped (outposts are only sent to players on their own landscape).
            foreach (int index in have.ToList())
                if (!byIndex.TryGetValue(index, out Outpost gone))
                    have.Remove(index);
                else if (gone.Zone != zone || Vector3.Distance(gone.Floor, session.Position) > DropRange)
                {
                    have.Remove(index);
                    var remove = gone.Props.Select(p => p.Guid).Append(gone.Crystal.Guid).Append(gone.Chest.Guid);
                    foreach (ulong guid in remove)
                        session.Send(EntityPackets.Remove(guid));
                }
            foreach (Outpost o in InZone(zone))
            {
                float d = Vector3.Distance(o.Floor, session.Position);
                if (d <= ViewRange && have.Add(o.Index))
                {
                    foreach (PlayerUpdateAddLightweightProp p in o.Props)
                        session.EnqueueMessage(p);
                    session.EnqueueMessage(o.Crystal);
                    if (o.ChestReady)
                        SendChest(session, o);
                    var flagging = new DynamicInteractionFlagging();
                    flagging.Guids.Add(o.Crystal.Guid);
                    flagging.Guids.Add(o.Chest.Guid);
                    session.EnqueueMessage(flagging);
                    if (o.EliteDead)
                        HitEffects.PlayOn(o.Crystal.Guid, CrystalLight, new[] { session });
                }
                // The outpost's name is the client's walk-on banner of its site (OutpostSites, L102); the first-time help as
                // players come in.
                if (d <= NameRange && seen.Add(o.Index))
                    FirstTimeEvents.Trigger(session, FirstTimeEvents.Outpost);
            }
            // The banner sites of the outposts streamed to this player (added / removed in one packet).
            OutpostSites.Sync(session, have);
        }

        private static void SendChest(Player session, Outpost o)
        {
            session.EnqueueMessage(o.Chest);
            HitEffects.PlayOn(o.Chest.Guid, ChestGlow, new[] { session });
        }

        private static List<Player> Viewers(Outpost o)
        {
            lock (sync)
                return sent.Where(s => s.Value.Contains(o.Index)).Select(s => s.Key).ToList();
        }

        public static void Forget(Player session)
        {
            lock (sync)
            {
                sent.Remove(session);
                named.Remove(session);
                channels.Remove(session);
                openOffers.Remove(session);
            }
            OutpostSites.Forget(session);
        }
    }
}

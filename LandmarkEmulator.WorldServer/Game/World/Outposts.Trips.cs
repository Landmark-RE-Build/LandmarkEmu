// Outposts.Trips.cs: part of the partial class Outposts (main file: Outposts.cs).
//
// The "Eureka!" trip from a used crystal to another cavern: the offer and its token, the group's shared pick (also
// across worlds) and the arrival from another world. The pick tables and hold time (initialised) stay in the main file.

namespace LandmarkEmulator.WorldServer.Game.World
{
    public static partial class Outposts
    {
        /// <summary>NextUndergroundOffer (0xFC sub 0x0C, <see cref="TeleportNextUndergroundOffer"/>): the client's "Eureka!" dialog with the trip button.</summary>
        private static void SendNextCaveOffer(Player session)
        {
            ulong token = (ulong)random.NextInt64(1, long.MaxValue);
            lock (sync)
                openOffers[session] = token;
            session.Send(new TeleportNextUndergroundOffer { Token = token });
        }

        /// <summary>The reply's token matches the player's open offer (used up here).</summary>
        public static bool TakeOffer(Player session, ulong token)
        {
            lock (sync)
                return openOffers.TryGetValue(session, out ulong open) && open == token && openOffers.Remove(session);
        }

        private sealed record GroupPick(Outpost To, Landscapes.OtherWorldInfo World, uint Zone, DateTime Until);

        /// <summary>
        /// NextUndergroundReply (0xFC sub 0x0D {u64}; 0.695 FUN_14316e830 "same", coverage-695.md): off to another outpost's
        /// cavern - "Lost Crystals can now teleport you to other worlds and biomes each time they're used" (7 Jun 2016,
        /// P5734). The client's offer packet carries no destination (audit fact 4): the pick is the server's.
        /// <list type="number">
        /// <item>Other worlds (OPEN-LEADS L131; "world" = server in the game's words, see <see cref="CrossWorld.CavernTripsEnabled"/>):
        /// with CavernTripsOtherWorlds on and other worlds on this gateway, this world and each of them are equally likely;
        /// another world gets the player handed over to one of its Chaos Cavern landscapes, and it picks the outpost there
        /// (<see cref="ArriveFromOtherWorld"/>) [I].</item>
        /// <item>Here: any landscape whose outposts are placed, preferring another landscape with another cave biome (below).</item>
        /// </list>
        /// [I] Each trip also queues one random landscape whose outposts aren't placed yet, so the network grows with use (as
        /// Caves.TravelRandom does).
        /// </summary>
        public static void NextCave(Player session)
        {
            if (Caves.Landscapes.Count > 0 && Caves.Landscapes[random.Next(Caves.Landscapes.Count)] is uint someLand && !Ready(someLand))
                Prepare(someLand);
            Outpost here = InZone(session.ZoneId).OrderBy(o => Vector3.Distance(o.Floor, session.Position)).FirstOrDefault();
            // Group members using the same crystal go to the same next Chaos Cavern (P5203): the first member's
            // pick holds for the group at that crystal for a few minutes (ours).
            (uint Group, int From)? key = Groups.IdOf(session) is uint gid && here != null ? (gid, here.Index) : null;
            GroupPick held = null;
            lock (groupNext)
                if (key is (uint, int) k0 && groupNext.TryGetValue(k0, out GroupPick picked) && picked.Until > GameClock.UtcNow)
                    held = picked;
            // Another world (L131): the group's, else the roll.
            Landscapes.OtherWorldInfo world = held != null ? held.World : CrossWorld.RollTripWorld(session);
            if (world != null)
            {
                uint land = held?.Zone ?? CrossWorld.TripLandscape(session, Caves.Landscapes);
                if (land != 0 && CrossWorld.CavernTrip(session, world, land, Internal.CavernTripKind.LostCrystal))
                {
                    if (key is (uint, int) k1)
                        lock (groupNext)
                            groupNext[k1] = new GroupPick(null, world, land, GameClock.UtcNow + GroupPickHold);
                    return;
                }
                held = null;   // that world can't be reached now: a cavern here
            }
            Outpost to = held?.To;
            if (to == null)
            {
                // Caverns whose crystal the player can still loot first (P5847: trips into recently looted caverns gave
                // nothing).
                List<Outpost> others = outposts.Where(o => o != here && !LockedOut(session, o)).ToList();
                if (others.Count == 0)
                    others = outposts.Where(o => o != here).ToList();
                // Other worlds and biomes (P5734, 7 Jun 2016) after players reported landing in the same cavern every
                // time (May 2016 threads; trace/0695/agent-leads2-c.md L129): on this world, prefer another landscape with
                // another cave biome, then another landscape, then another biome here [I: the order is ours].
                uint hereBiome = here != null ? BiomeOf(here.Cavern) : 0;
                List<Outpost> elsewhere = others.Where(o => o.Zone != session.ZoneId && BiomeOf(o.Cavern) != hereBiome).ToList();
                if (elsewhere.Count == 0)
                    elsewhere = others.Where(o => o.Zone != session.ZoneId).ToList();
                if (elsewhere.Count == 0)
                    elsewhere = others.Where(o => BiomeOf(o.Cavern) != hereBiome).ToList();
                if (elsewhere.Count > 0)
                    others = elsewhere;
                if (others.Count == 0)
                {
                    Caves.TravelRandom(session);
                    return;
                }
                to = others[random.Next(others.Count)];
            }
            if (key is (uint, int) k2)
                lock (groupNext)
                    groupNext[k2] = new GroupPick(to, null, 0, GameClock.UtcNow + GroupPickHold);
            // The cavern's own floor (a cave-piece floor the client always accepts; the ruin's standing spot isn't
            // proven yet: L94); on another landscape through its re-zone.
            Vector3 at = Caves.FloorOf(to.Cavern) + new Vector3(0f, 1f, 0f);
            if (to.Zone == session.ZoneId)
                Teleport.To(session, at, snapToGround: false, loadingScreen: true);
            else
                Teleport.ToZone(session, at, to.Zone);
            log.Info($"{session.CharacterName} follows the leyline to {to.Name} (landscape {to.Zone}).");
        }

        /// <summary>
        /// A Lost Crystal trip from another world (L131; <see cref="CrossWorld.ArriveOnCavernTrip"/>): to an outpost's cavern
        /// on the landscape the player was handed to - one whose crystal they can still loot (the lockouts are the
        /// character's, P5847) - else on any landscape here whose outposts are placed (that landscape is queued meanwhile),
        /// else a random cavern (Caves.TravelRandom). Group members who come from the same crystal share the pick.
        /// </summary>
        public static void ArriveFromOtherWorld(Player session)
        {
            uint zone = session.ZoneId;
            if (!Ready(zone))
                Prepare(zone);
            uint? group = Groups.IdOf(session);
            Outpost to = null;
            lock (arrivalPicks)
                if (group is uint g && arrivalPicks.TryGetValue((g, zone), out var picked) && picked.Until > GameClock.UtcNow)
                    to = picked.To;
            if (to == null)
            {
                List<Outpost> pool = outposts.Where(o => o.Zone == zone && !LockedOut(session, o)).ToList();
                if (pool.Count == 0)
                    pool = outposts.Where(o => !LockedOut(session, o)).ToList();
                if (pool.Count == 0)
                    pool = outposts.ToList();
                if (pool.Count == 0)
                {
                    Caves.TravelRandom(session);
                    return;
                }
                to = pool[random.Next(pool.Count)];
            }
            if (group is uint g2)
                lock (arrivalPicks)
                    arrivalPicks[(g2, zone)] = (to, GameClock.UtcNow + GroupPickHold);
            // A real re-zone either way: the client is still on the world it came from (Player.FullRezoneNext).
            Teleport.ToZone(session, Caves.FloorOf(to.Cavern) + new Vector3(0f, 1f, 0f), to.Zone, snapToGround: false);
            log.Info($"{session.CharacterName} arrives from another world's Lost Crystal at {to.Name} (landscape {to.Zone}).");
        }

        /// <summary>A cavern's cave biome (VoxelBiomes id; 0 when unknown).</summary>
        private static uint BiomeOf(int cavern) => cavern >= 0 && cavern < Caves.Caverns.Count ? Caves.Caverns[cavern].Biome : 0;
    }
}

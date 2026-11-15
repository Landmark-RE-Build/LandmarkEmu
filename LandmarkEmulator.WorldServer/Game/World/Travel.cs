namespace LandmarkEmulator.WorldServer.Game.World
{
    /// <summary>
    /// Travel window requests that go through TeleportBase 0xFC (u8 sub; the models are
    /// <c>Protocol/Zone/Messages/Teleport/</c>, one handler method each in <c>Network/Handlers/World/TeleportHandler</c>).
    /// Sub 2 RequestLocations (Other Worlds) is answered with sub 3 Locations; only one world exists on this server, so
    /// both lists are empty for now. Sub 0x0B RandomUndergroundRequest sends the player to a random cavern
    /// (<see cref="Caves"/>), on another world of the gateway when the trip's world roll says so (OPEN-LEADS L131,
    /// <see cref="CrossWorld.CavernTripsEnabled"/>).
    /// </summary>
    public static class Travel
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>RequestLocations (sub 2): the Travel window's worlds and landscapes.</summary>
        public static void RequestLocations(Player player) => Landscapes.SendLocations(player);

        /// <summary>
        /// TeleportRequest (sub 4): another world's landscape hands the player over to that world (B.10); this world's
        /// landscapes may be full, and the travel queue (L60) holds the player until a place frees.
        /// </summary>
        public static void Request(Player player, uint world, uint zone)
        {
            if (world != Landscapes.WorldId && Landscapes.OtherWorld(world) is Landscapes.OtherWorldInfo other)
                CrossWorld.Travel(player, other, zone);
            else if (!TravelQueue.Request(player, world, zone))
                Landscapes.TravelTo(player, zone);
        }

        /// <summary>
        /// TeleportToQueuedLocation (sub 6), the travel queue's Accept, on the World channel: the world-channel back end's
        /// (<see cref="TravelQueue"/>, L60), handed the request. False when it did not take the request (the handler then
        /// logs it as an unknown one).
        /// </summary>
        public static bool QueueRequest(Player player, TeleportToQueuedLocation request)
            => WorldChannelServices.WorldChannel.TeleportQueueRequest(player, request);

        /// <summary>
        /// TeleportCancelQueue (sub 7), the travel queue's Cancel, on the World channel: as
        /// <see cref="QueueRequest(Player, TeleportToQueuedLocation)"/>. False when the back end did not take it.
        /// </summary>
        public static bool QueueRequest(Player player, TeleportCancelQueue request)
            => WorldChannelServices.WorldChannel.TeleportQueueRequest(player, request);

        /// <summary>
        /// TeleportIntraZoneRequest (sub 8, FUN_1430c8260), the game editor's Go To (FUN_14343ecd0: a spot next to the
        /// prop): only served for a player editing a game, to a point on that game's build site.
        /// </summary>
        public static void IntraZone(Player player, Vector3 to)
        {
            if (InstancedGames.MayGoTo(player, to))
                Teleport.To(player, to, snapToGround: false);
            else
                log.Info($"{player.CharacterName}: intra-zone teleport to {to} refused.");
        }

        /// <summary>
        /// TeleportPlayEffectRequest (sub 9, 0.695 FUN_1431736e0), sent by teleporter areas (trace/0695/movers-695.md §4):
        /// a Translocation Pad's departure / arrival effect (Props.Movers, E.1). A request too short for its fields plays
        /// nothing.
        /// </summary>
        public static void PlayEffect(Player player, TeleportPlayEffectRequest request) => Props.TeleportEffect(player, request);

        /// <summary>
        /// TeleportManagedRequest (sub 0x0A, FUN_143173480): a Translocation Pad sends the player to its pack's other pad
        /// (Props.Movers, E.1). A request too short for the pad's guid moves nobody.
        /// </summary>
        public static void Managed(Player player, TeleportManagedRequest request) => Props.ManagedTeleport(player, request);

        /// <summary>
        /// RandomUndergroundRequest (sub 0x0B): another world first when the roll says so (L131, CavernTripsOtherWorlds),
        /// else this world's landscape-then-graveyard roll.
        /// </summary>
        public static void RandomUnderground(Player player)
        {
            if (!Caves.TravelToOtherWorld(player))
                Caves.TravelRandom(player);
        }

        /// <summary>
        /// NextUndergroundReply (sub 0x0D {u64}): the Lost Crystal's "Eureka!" dialog accepted (Outposts), for the offer
        /// whose token it echoes (F9).
        /// </summary>
        public static void NextUnderground(Player player, ulong token)
        {
            if (Outposts.TakeOffer(player, token))
                Outposts.NextCave(player);
        }
    }
}

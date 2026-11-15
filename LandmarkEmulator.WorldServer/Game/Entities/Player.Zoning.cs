// Player.Zoning.cs: part of the partial class Player (main file: Player.cs).
//
// Re-zones and arrivals: the re-zone in flight and its flags, the landscape the player is on, server-side moves
// (teleports) and the arrival that follows, and the stream holds (arrival, pending re-zone, loading screen); then the
// re-attach re-zone and where an arrival from another world goes. Moved whole from WorldSession.Zoning.cs in rewrite
// step P3c (B9: the stream holds are the Player's), with the re-attach and transfer arrival from
// WorldSession.Character.cs (docs/refactor-plan.md "The Player entity").

namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public partial class Player
    {
        /// <summary>Where a re-zone (<see cref="Game.World.Teleport.Rezone"/>) is taking the player, until the client confirms it.</summary>
        public Vector3? RezoneTarget { get; set; }
        /// <summary>When the pending re-zone (<see cref="RezoneTarget"/>) was sent.</summary>
        public DateTime RezoneStarted { get; set; }

        /// <summary>
        /// Counts the re-zones sent to this client (Teleport.RezoneNow, one per ClientBeginZoning). An arrival hold
        /// (ZoneIn.ClientIsReady → Teleport.After) captures it and does nothing when it has changed meanwhile: the
        /// hold belonged to a re-zone the client has already left, and its zone-done flags would arrive in the middle of
        /// the next load (review 2026-10-18 #3).
        /// </summary>
        public int RezoneSerial { get; set; }

        /// <summary>
        /// A real re-zone (ClientBeginZoning) went out and its arrival (Teleport.FinishRezone) has not run yet; unlike
        /// <see cref="RezoneTarget"/> it is not set by a short move or by a re-zone still waiting to be sent. Another
        /// landscape's re-zone waits for it (Teleport.Rezone: one zone change at a time).
        /// </summary>
        public bool RezoneInFlight { get; set; }

        /// <summary>Where the re-zone in flight put the client (ClientBeginZoning's position), to see if it was retargeted.</summary>
        public Vector3 RezoneZonedTo { get; set; }

        /// <summary>This re-zone already sent the Spire's props ahead of the zone-done flags (ZoneIn.ClientIsReady).</summary>
        public bool SpireSentEarly { get; set; }

        /// <summary>The last re-zone moved the player to another landscape (false: same landscape; the client deletes its
        /// entities either way).</summary>
        public bool RezoneChangedLandscape { get; set; }

        /// <summary>
        /// The next move must be a real re-zone (ClientBeginZoning), never a TeleportToLocation in place: set while an arrival
        /// from another world places the player (<see cref="ReattachRezone"/>). The client still has the other world's
        /// terrain and entities then, and only ClientBeginZoning carries the new world id (+0xa8) that makes it change world
        /// (Teleport.RezoneNow; OPEN-LEADS L114) — a short move on the same landscape id would leave it on the old world's
        /// copy. <see cref="Game.World.Teleport.To"/> honours it while it is set.
        /// </summary>
        public bool FullRezoneNext { get; set; }

        /// <summary>The landscape the player is on (StaticZoneData zone id, <see cref="Game.World.Landscapes"/>).</summary>
        public uint ZoneId => currentCharacter?.ZoneId ?? TerrainStore.HomeContinent;

        /// <summary>Moves the player to another landscape (saved with the position).</summary>
        public void SetZone(uint zoneId)
        {
            if (currentCharacter == null)
                return;
            currentCharacter.ZoneId = zoneId;
            ulong characterId = currentCharacter.Id;
            Db.Characters.SaveFields(new CharacterModel { Id = characterId },
                model => model.ZoneId = zoneId, nameof(CharacterModel.ZoneId));
        }

        /// <summary>True when the player is on the landscape whose terrain, trees, caves and sites the server keeps.</summary>
        public bool OnHomeContinent => ZoneId == TerrainStore.HomeContinent;

        /// <summary>
        /// Server-side move (teleport): the client is told separately; this keeps our copy in step. The player is then
        /// "arriving" until the client reports a position near the destination (or a minute passes): a long teleport
        /// makes the client reload its terrain engine, and entities streamed to it during that reload have hung it
        /// (its watchdog then kills it), so surface objects wait for the arrival.
        /// </summary>
        public void SetPosition(Vector3 position)
        {
            lastPosition = position;
            positionDirty = true;
            arrivalTarget = position;
            arrivingUntil = GameClock.UtcNow.AddSeconds(60);
            Game.Progression.Achievements.Moved(this, position);
        }

        private Vector3 arrivalTarget;
        private DateTime? arrivingUntil;
        private const float ArrivalRadius = 50f;

        /// <summary>True between a teleport and the client's first position update at the destination.</summary>
        public bool IsArriving => arrivingUntil is DateTime until && GameClock.UtcNow < until;

        /// <summary>
        /// World streams (creatures, gathering nodes, chests, outposts) wait while the player is arriving or a re-zone is
        /// still loading (<see cref="RezoneTarget"/> set until ClientIsReady). The client can report a position at the
        /// destination before it is ready, which ended the arrival; creatures streamed then were kept by the client and
        /// sent again by PlayerManager.Reintroduce at ClientIsReady, and the client refused every repeat
        /// (LightweightProxy.log "Failed to spawn ProxiedCharacter": an entity with that guid already exists,
        /// FUN_142eeb3c0), 107 in one session of cave trips (2026-10-14).
        /// Since 2026-10-21 also while the login's or re-zone's loading screen is still up (<see cref="LoadingHoldsStreams"/>,
        /// setting StreamHoldUntilLoaded): the asset burst then waits until the client's terrain has meshed (the 64
        /// allocator-slot race on 16+ thread CPUs, docs/terrain.md "Allocator slots").
        /// </summary>
        public bool StreamsOnHold => IsArriving
            || (RezoneTarget != null && GameClock.UtcNow - RezoneStarted < Game.World.Teleport.PendingRezoneLimit)
            || LoadingHoldsStreams;

        /// <summary>
        /// The loading-screen stream hold (setting StreamHoldUntilLoaded, Game.Sessions.PlayerManager "Stream hold"): until the
        /// client's ClientLoading {0} for this login or re-zone, at most until this time (UTC ticks; 0 = no hold). Kept
        /// here, outside PlayerManager's lock, as every stream tick asks <see cref="StreamsOnHold"/>; PlayerManager sets
        /// and clears it under its lock and runs the held sends when it ends.
        /// </summary>
        private long streamHoldUntilTicks;

        /// <summary>The loading-screen stream hold is on (<see cref="streamHoldUntilTicks"/>).</summary>
        public bool LoadingHoldsStreams
        {
            get
            {
                long until = System.Threading.Interlocked.Read(ref streamHoldUntilTicks);
                return until != 0 && GameClock.UtcNow.Ticks < until;
            }
        }

        /// <summary>Starts or moves the loading-screen stream hold's end (PlayerManager only).</summary>
        internal void HoldStreamsUntil(DateTime until) => System.Threading.Interlocked.Exchange(ref streamHoldUntilTicks, until.Ticks);

        /// <summary>Ends the loading-screen stream hold (PlayerManager only).</summary>
        internal void ReleaseStreamHold() => System.Threading.Interlocked.Exchange(ref streamHoldUntilTicks, 0);

        /// <summary>
        /// The client confirmed a re-zone (its repeat ClientIsReady, sent while the loading screen still waits for the
        /// server's confirmation packets): the arrival ends a few seconds later even without a position update. A
        /// player standing still after a teleport sends none, and until then nothing was streamed to them for a whole
        /// minute (2026-10-12: a boss spawned 45 s after a teleport never reached the idle test client).
        /// </summary>
        public void ArrivalConfirmed()
        {
            DateTime soon = GameClock.UtcNow.Add(ArrivalSettle);
            if (arrivingUntil is DateTime until && until > soon)
                arrivingUntil = soon;
        }

        // The re-attach (moved from WorldSession.Character.cs; OnReattach in Player.Lifecycle.cs sets them, TickBeforeSend
        // runs the re-zone when it is due).
        /// <summary>The re-attach is an arrival from another world (its re-zone goes to the saved landscape's arrival).</summary>
        private bool transferArrival;
        /// <summary>An arrival from another world by Travel to Friend: the friend to land beside (0 = none).</summary>
        private ulong transferArriveNear;
        /// <summary>An arrival from another world for a Game Finder match (L31): the site game to join (0 = none).</summary>
        private ulong transferJoinGame;
        /// <summary>That match's way back after the game (FinderReturnHome on the world it came from; unset = stays here).</summary>
        private Internal.WorldSpot transferReturnTo;
        /// <summary>An arrival back from a Game Finder trip: the spot it left from (unset = the landscape's usual arrival).</summary>
        private Internal.WorldSpot transferArriveAt;
        /// <summary>An arrival from another world on a Lost Crystal / Underground Adventure trip (L131): a cavern here.</summary>
        private Internal.CavernTripKind transferCavernTrip;

        private DateTime? reattachRezoneDue;

        /// <summary>The re-zone that rebuilds a re-attached client's world, once.</summary>
        private void ReattachRezone()
        {
            if (reattachRezoneDue == null)
                return;
            reattachRezoneDue = null;
            if (transferArrival)
            {
                transferArrival = false;
                ulong near = transferArriveNear, join = transferJoinGame;
                Internal.WorldSpot returnTo = transferReturnTo, arriveAt = transferArriveAt;
                Internal.CavernTripKind trip = transferCavernTrip;
                transferArriveNear = 0;
                transferJoinGame = 0;
                transferReturnTo = default;
                transferArriveAt = default;
                transferCavernTrip = Internal.CavernTripKind.None;
                // Whatever places the player now must zone for real (FullRezoneNext): the client is still on the other
                // world, often on a landscape with this same id.
                FullRezoneNext = true;
                try
                {
                    PlaceTransferArrival(near, join, returnTo, arriveAt, trip);
                }
                finally
                {
                    FullRezoneNext = false;
                }
                return;
            }
            Game.World.Teleport.Rezone(this, Position);
        }

        /// <summary>Where an arrival from another world goes (<see cref="ReattachRezone"/>): the first that applies.</summary>
        private void PlaceTransferArrival(ulong near, ulong join, Internal.WorldSpot returnTo, Internal.WorldSpot arriveAt,
            Internal.CavernTripKind trip)
        {
            if (join != 0)
            {
                bool joining = Game.Games.InstancedGames.ArriveToJoin(this, join);
                // Taken back home after the game (or at once when it's gone) when the world they came from asked for it.
                Game.Games.InstancedGames.ExpectReturn(this, join, returnTo, joining);
                if (joining)
                    return;
            }
            if (arriveAt.IsSet && arriveAt.Zone == ZoneId)
            {
                // Back from a Game Finder trip on another world: to the spot they left from.
                Game.World.Teleport.Rezone(this, new Vector3(arriveAt.X, arriveAt.Y, arriveAt.Z), arriveAt.Zone);
                log.Info($"{CharacterName} is back from another world's game at the spot they left from.");
                return;
            }
            // A Lost Crystal / Underground Adventure trip from another world (L131): a cavern of this world (beside the
            // group member they follow, for an accepted group trip).
            if (trip != Internal.CavernTripKind.None && Game.World.CrossWorld.ArriveOnCavernTrip(this, trip, near))
                return;
            if (near != 0 && Game.Combat.Abilities.ArriveBesideFriend(this, near))
                return;
            Game.World.Landscapes.TravelTo(this, ZoneId);
        }
    }
}

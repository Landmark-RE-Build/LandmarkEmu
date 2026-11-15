// StoryTools.Spawns.cs: part of the partial class StoryTools (main file: StoryTools.cs).
//
// Story creatures and arrivals: spawning a spawner's creature, players arriving at a site (Starting Location, Respawn
// Points as respawn sites), creature events from the creature code (arrived, combat, died) and the players and live
// creatures on a site.

namespace LandmarkEmulator.WorldServer.Game.Games
{
    public static partial class StoryTools
    {
        private static void Spawn(Site site, Running r, int depth)
        {
            r.RespawnAt = null;
            // The creature's kind comes from the prop; its shown name is the spawner's own name when the builder gave it one
            // (TASKS 6.30, P4227 "creature name"; the creature itself can't be renamed: it is the spawner that is).
            // "Spawn With Weapons Equipped" (row 40, P6511): every (re)spawn starts as the row says; Links change it later.
            r.Creature = Creatures.SpawnStory(site.Zone, r.Position, r.Name, r.PropId, r.CustomName,
                PropSettings.Get(r.Guid, PropSettings.HealthPercent), PropSettings.Get(r.Guid, PropSettings.DamagePercent),
                PropSettings.Choice(r.Guid, PropSettings.SpawnWeapons) == Creatures.AnimNpcWeaponsEquipped, site.ClaimId,
                Props.Find(r.Guid) is { } prop ? Creatures.HeadingOf(prop.Spawn.Rotation) : null);
            // Its Damages Terrain (row 105): whether a fungus / mine leaves a crater (VoxelDestruction.CreatureBlast).
            if (r.Creature != 0)
                Creatures.StoryDamagesTerrain(r.Creature, PropSettings.Get(r.Guid, PropSettings.DamagesTerrain) != 0);
            // The spawner's Reaction (row 17): how the creature starts out; Links can change it later.
            uint reaction = PropSettings.Choice(r.Guid, PropSettings.SpawnerReaction);
            if (r.Creature != 0 && reaction != 0)
                Creatures.StoryFaction(r.Creature, (int)reaction);
            // Its Combat Tactics (row 31).
            uint tactics = PropSettings.Choice(r.Guid, PropSettings.SpawnerAi);
            if (r.Creature != 0 && tactics != 0)
                Creatures.StoryTactics(r.Creature, (int)tactics);
            // The mood / stance its Story Nodes last gave it (KeepPose): played to whoever sees it now, kept for later viewers.
            if (r.Creature != 0 && PosePersists)
            {
                uint? mood = PropSettings.TryGetSaved(r.Guid, KeptMoodKey, out float m) ? (uint)m : null;
                uint? stance = PropSettings.TryGetSaved(r.Guid, KeptStanceKey, out float s) ? (uint)s : null;
                if (mood != null || stance != null)
                {
                    r.Mood = mood ?? r.Mood;
                    Creatures.StoryPose(r.Creature, mood, stance, play: true);
                }
            }
            Fire(site, r, CreatureSpawns, new Context(null, r.Creature), depth);
        }

        /// <summary>A player left the world.</summary>
        public static void Forget(Player session)
        {
            lock (sync)
                arriving.Remove(session);
        }

        /// <summary>A player is being moved to a build site (travel or respawn there); its Starting Location (or the
        /// Respawn Point <paramref name="point"/> they respawn at) hears of it once they have arrived
        /// (<see cref="PlayerArrived"/>).</summary>
        public static void ExpectArrival(Player session, ulong claimId, bool respawn, ulong point = 0)
        {
            lock (sync)
                arriving[session] = (claimId, respawn, point);
        }

        /// <summary>Name of a Respawn Point 2701 as a respawn site (text 577587 "Respawn Point"; Health logs it).</summary>
        private static string RespawnPointName
            => Shared.GameTable.Text.TextManager.Instance.GetTextForId(577587) is string s && s.Length > 0 ? s : "Respawn Point";

        /// <summary>
        /// Where the death window's Flee takes a player who died at <paramref name="from"/> (Health.HandleRespawn, and the
        /// spot it shows in RespawnLocations): <see cref="Graveyards.Nearest"/>, except that while the site they died on
        /// is in Play Mode its <b>enabled</b> Respawn Points (2701) are site entries too and the nearest of them all wins
        /// (P6177; help page ScriptObj_RespawnLoc_FTE: Luminaries who flee are sent to the closest active point; the
        /// Starting Location can't be turned off and stays one of them). In Edit Mode, or off a site, nothing changes:
        /// 2701 points are not respawn sites then (plan-storytools-next.md Spec 8).
        ///
        /// With <paramref name="respawning"/> (the player is really being sent there) and a Respawn Point chosen, the
        /// point's "When a Luminary respawns at this Build Site..." (574557) is armed for their arrival — that point only
        /// (wiki: only at the location used). A Starting Location chosen keeps Health's own arrival call (Name "Build
        /// Site"), so its 574557 runs as before.
        ///
        /// Ours (inferred): the player stands 0.5 m above the point (as Graveyards does for Starting Locations). Facing
        /// the prop's rotation (wiki) is not done: Teleport.ToZone has no heading.
        /// </summary>
        public static Graveyards.Site RespawnSite(Player session, System.Numerics.Vector3 from, bool respawning)
        {
            Graveyards.Site nearest = Graveyards.Nearest(session, from);
            ulong diedOn = Claims.ClaimAt(session.ZoneId, from) ?? 0;
            Site site = null;
            if (diedOn != 0)
                lock (sync)
                    site = sites.GetValueOrDefault(diedOn);
            if (site == null || site.Zone != session.ZoneId)
                return nearest;
            Running point = site.Props.Values.Where(r => r.PropId == RespawnPointProp && r.Enabled)
                .OrderBy(r => System.Numerics.Vector3.Distance(r.Position, from)).FirstOrDefault();
            if (point == null)
                return nearest;
            // A site entry Graveyards found (Starting Location, or a graveyard / 1225 point on this site) that is nearer wins.
            if (nearest != null && nearest.ClaimId == diedOn && nearest.Zone == session.ZoneId
                && System.Numerics.Vector3.Distance(nearest.Position, from) < System.Numerics.Vector3.Distance(point.Position, from))
                return nearest;
            if (respawning)
                ExpectArrival(session, diedOn, respawn: true, point: point.Guid);
            return new Graveyards.Site(point.Guid, RespawnPointName, point.Position + new System.Numerics.Vector3(0f, 0.5f, 0f),
                site.Zone, diedOn);
        }

        /// <summary>
        /// A re-zone finished (Teleport.FinishRezone). If it brought the player to a site in Play Mode, the site's Starting
        /// Location runs "When a Luminary teleports to / respawns at this Build Site..." — or, when they respawned at a
        /// Respawn Point, that point alone runs its "respawns" Links (not earlier: anything sent with the re-zone can hang
        /// the client).
        /// </summary>
        public static void PlayerArrived(Player session)
        {
            (ulong ClaimId, bool Respawn, ulong Point) a;
            Site site;
            lock (sync)
            {
                if (!arriving.Remove(session, out a))
                    return;
                site = sites.GetValueOrDefault(a.ClaimId);
            }
            if (site == null)
                return;
            if (a.Point != 0)
            {
                if (site.Props.TryGetValue(a.Point, out Running point))
                    Fire(site, point, LuminaryRespawnsHere, new Context(session, 0), 0);
                log.Info($"{session.CharacterName} respawned at respawn point 0x{a.Point:X} on site {a.ClaimId} (Play Mode).");
                return;
            }
            foreach (Running start in site.Props.Values.Where(r => r.PropId == StartingLocationProp).ToList())
                Fire(site, start, a.Respawn ? LuminaryRespawnsHere : LuminaryTeleportsHere, new Context(session, 0), 0);
            log.Info($"{session.CharacterName} {(a.Respawn ? "respawned" : "arrived")} at site {a.ClaimId} (Play Mode).");
        }

        /// <summary>A story creature reached the Travel Point it was sent to: the point's "a creature arrives" Links run.</summary>
        public static void CreatureArrived(ulong creature, ulong travelPoint)
        {
            Site site = SiteOf(travelPoint);
            if (site != null && site.Props.TryGetValue(travelPoint, out Running point))
            {
                log.Info($"Story creature 0x{creature:X} arrived at travel point 0x{travelPoint:X}.");
                Fire(site, point, CreatureArrives, new Context(null, creature), 0);
            }
        }

        /// <summary>A story creature started (or stopped) fighting: its spawner's combat Links run.</summary>
        public static void CreatureCombat(ulong creature, bool entered)
        {
            Site site;
            Running spawner;
            lock (sync)
            {
                site = sites.Values.FirstOrDefault(s => s.Props.Values.Any(r => creature != 0 && r.Creature == creature));
                spawner = site?.Props.Values.First(r => creature != 0 && r.Creature == creature);
            }
            if (spawner != null)
                Fire(site, spawner, entered ? CreatureEntersCombat : CreatureExitsCombat, new Context(null, creature), 0);
        }

        /// <summary>A story creature died (Creatures.Kill): its spawner's "dies" Links run, and it comes back later.</summary>
        public static void CreatureDied(ulong creature, Player killer)
        {
            Site site;
            Running spawner;
            lock (sync)
            {
                site = sites.Values.FirstOrDefault(s => s.Props.Values.Any(r => creature != 0 && r.Creature == creature));
                spawner = site?.Props.Values.First(r => creature != 0 && r.Creature == creature);
            }
            if (spawner == null)
                return;
            spawner.Creature = 0;
            spawner.RespawnAt = PropSettings.Get(spawner.Guid, PropSettings.RespawnEnabled) != 0
                ? GameClock.UtcNow + TimeSpan.FromSeconds(PropSettings.Get(spawner.Guid, PropSettings.SpawnDelay))
                : null;
            Fire(site, spawner, CreatureDies, new Context(killer, creature), 0);
        }

        private static List<Player> PlayersOn(Site site)
            => PlayerManager.InZone(site.Zone).Where(p => Claims.ClaimAt(p.ZoneId, p.Position) == site.ClaimId).ToList();

        /// <summary>Living story creatures on a site in Play Mode (0 when it isn't).</summary>
        public static int LiveCreaturesOn(ulong claimId)
        {
            lock (sync)
                return sites.TryGetValue(claimId, out Site site) ? site.Props.Values.Count(r => r.Creature != 0) : 0;
        }
    }
}

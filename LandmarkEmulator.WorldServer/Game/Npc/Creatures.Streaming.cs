// Creatures.Streaming.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// What each player sees: once-a-second streaming of surface regions, caverns and deep story creatures, the spawn
// packet, removals, who views a creature, and forgetting a player who left.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        /// <summary>
        /// Drops what was sent to a player who left, and any creature chasing them gives up.
        /// </summary>
        public static void Forget(Player session)
        {
            ForgetBosses(session);
            lock (lifeShown)
                lifeShown.Remove(session);
            lock (sync)
            {
                sent.Remove(session);
                cavernsSent.Remove(session);
                deepStorySent.Remove(session);
                foreach (Creature c in regions.Values.SelectMany(r => r).Concat(cavernGroups.Values.SelectMany(g => g)))
                    if (c.Target == session)
                        c.Target = null;
            }
        }

        /// <summary>
        /// Does the creature still stand on its viewers' clients? A living one, or an exploder that went off and lingers
        /// for <see cref="BlastLinger"/> until <see cref="Creature.RemoveAt"/> (its blast plays on the entity). Removals use
        /// this, not <see cref="Alive"/>: a viewer who lost the region, cavern or deep-story slot during the linger never got
        /// the removal, and kept the dead entity with its Life and health bar until a re-zone (review of 38cac522).
        /// </summary>
        private static bool OnClient(Creature c) => c.State != State.Dead || c.RemoveAt != default;

        public static IEnumerable<Player> ViewersOfGuid(ulong guid) => Find(guid) is Creature c ? ViewersOf(c) : Enumerable.Empty<Player>();

        /// <summary>Depth below the ground (m) at which surface objects are dropped, and above which they return.</summary>
        private const float UndergroundDropDepth = 60f, UndergroundShowDepth = 40f;

        /// <summary>
        /// Interest management: sends a player the creatures of regions within <see cref="ViewRange"/> and removes those of
        /// regions beyond <see cref="DropRange"/> (the gap stops regions flickering at the edge).
        /// </summary>
        private static void Stream(Player session)
        {
            uint zone = session.ZoneId;
            if (DevCommands.NoStreaming || session.StreamsOnHold)
                return;
            // No baked heights for this landscape: surface creatures can't stand on its ground (its Chaos Caverns stand on
            // the client's cave pieces and are streamed all the same).
            bool heights = TerrainHeights.Has(zone);
            if (!heights && !Caves.HasCaverns(zone))
                return;
            Vector3 p = session.Position;
            var spawns = new List<Creature>();
            var removals = new List<ulong>();
            lock (sync)
            {
                StreamCaverns(session, zone, p, spawns, removals);
                if (heights)
                    StreamSurface(session, zone, p, spawns, removals);
            }
            foreach (ulong guid in removals)
                RemoveFor(session, guid);
            foreach (Creature c in spawns)
                SendSpawn(session, c);
            SyncShownLife(session);
        }

        /// <summary>
        /// The surface regions around the player and the story creatures on cave build sites (a landscape with baked
        /// heights). Call inside the lock.
        /// </summary>
        private static void StreamSurface(Player session, uint zone, Vector3 p, List<Creature> spawns, List<ulong> removals)
        {
            if (!sent.TryGetValue(session, out var have))
                sent[session] = have = new HashSet<long>();
            // Surface objects aren't sent to players deep underground (caves), and are dropped once they get
            // there; the two depths differ so a player near the threshold doesn't flicker between them.
            float depth = TerrainHeights.DepthBelowGround(p, zone);
            bool hideSurface = depth > UndergroundDropDepth, showSurface = depth < UndergroundShowDepth;
            int r0x = (int)MathF.Floor((p.X - ViewRange) / RegionSize), r1x = (int)MathF.Floor((p.X + ViewRange) / RegionSize);
            int r0z = (int)MathF.Floor((p.Z - ViewRange) / RegionSize), r1z = (int)MathF.Floor((p.Z + ViewRange) / RegionSize);
            for (int rz = r0z; rz <= r1z; rz++)
                for (int rx = r0x; rx <= r1x; rx++)
                {
                    long key = Pack(zone, rx, rz);
                    if (!showSurface || have.Contains(key) || RegionDistance(rx, rz, p) > ViewRange)
                        continue;
                    have.Add(key);
                    spawns.AddRange(Region(zone, rx, rz).Where(c => c.State != State.Dead && !c.Deep));
                }
            foreach (long key in have.ToList())
            {
                (uint keyZone, int rx, int rz) = Unpack(key);
                if (!hideSurface && RegionDistance(rx, rz, p) <= DropRange)
                    continue;
                have.Remove(key);
                removals.AddRange(Region(keyZone, rx, rz).Where(c => OnClient(c) && !c.Deep).Select(c => c.Guid));
            }
            // Story creatures on cave build sites: shown by 3D distance, as the cavern groups.
            if (!deepStorySent.TryGetValue(session, out var deep))
                deepStorySent[session] = deep = new HashSet<ulong>();
            var here = regions.Values.SelectMany(r => r).Where(c => c.Story && c.Deep && c.Zone == zone).ToDictionary(c => c.Guid);
            // A deep exploder that went off stays listed until its removal (RemoveAt, sent by Think to ViewersOf, which reads
            // this set): dropping it at once left every deep viewer the dead entity with its Life and bar (review of 38cac522).
            foreach (ulong guid in deep.ToList())
                if (!here.TryGetValue(guid, out Creature c) || !OnClient(c) || Vector3.Distance(c.Position, p) > CavernDropRange)
                {
                    deep.Remove(guid);
                    if (c != null && OnClient(c))
                        removals.Add(guid);
                }
            foreach (Creature c in here.Values)
                if (c.State != State.Dead && Vector3.Distance(c.Position, p) <= CavernViewRange && deep.Add(c.Guid))
                    spawns.Add(c);
        }

        /// <summary>
        /// The Chaos Caverns of the player's landscape (every landscape with caves, F2): a cavern's group is shown by 3D
        /// distance, so players on the surface above don't get it; groups of another landscape are dropped. Call inside
        /// the lock.
        /// </summary>
        private static void StreamCaverns(Player session, uint zone, Vector3 p, List<Creature> spawns, List<ulong> removals)
        {
            if (!cavernsSent.TryGetValue(session, out var caverns))
                cavernsSent[session] = caverns = new HashSet<int>();
            foreach (int i in caverns.Where(i => Caves.ZoneOf(i) != zone).ToList())
            {
                caverns.Remove(i);
                removals.AddRange(CavernGroup(i).Where(OnClient).Select(c => c.Guid));
            }
            foreach (int i in Caves.In(zone))
            {
                float d = Vector3.Distance(CavernFloor(i), p);
                if (d <= CavernViewRange && caverns.Add(i))
                    spawns.AddRange(CavernGroup(i).Where(c => c.State != State.Dead));
                else if (d > CavernDropRange && caverns.Remove(i))
                    removals.AddRange(CavernGroup(i).Where(OnClient).Select(c => c.Guid));
            }
        }

        /// <summary>
        /// AddLightweightNpc for a creature: guid, transient id, name, model, position and facing.
        /// </summary>
        private static PlayerUpdateAddLightweightNpc BuildSpawn(Creature c) => new()
        {
            ControlMode = ControlMode,
            Guid = c.Guid,
            TransientId = c.TransientId,
            Name = c.DisplayName ?? c.Kind.Name,
            ModelId = c.Kind.Model,
            Scale = new Vector4(1f, 1f, 1f, 1f),
            Position = new Vector4(c.Position, 1f),
            Rotation = new Vector4(0f, MathF.Sin(c.Yaw / 2), 0f, MathF.Cos(c.Yaw / 2))
        };

        /// <summary>
        /// Shows a creature to a player, with its Life when they are within <see cref="LifeRange"/> (<see cref="SyncLife"/>:
        /// the name and health bar need it). The full data the client asks for next clears it, so <see cref="SendFull"/>
        /// sends it once more.
        /// </summary>
        private static void SendSpawn(Player session, Creature c)
        {
            session.EnqueueMessage(BuildSpawn(c));
            SyncLife(session, c, fresh: true);
            // NPC anim network state (WeaponIdle / NPC flag): live sends RequestAnimationSelection 502 on almost every
            // combat NPC at spawn (5IewoKPQE2BqKg6Q: 102× 502, 3× 353). Story Equipped still uses 352 (adds Class 1).
            SendNpcAnimState(session, c);
            // A shield block still up: the newcomer's sweeps stop on it too (Combat.BlockStance). The Delta's lookup
            // (FUN_142f85390) is the guid table every character is in; the full data later upgrades the same entity [I].
            Combat.BlockStance.Introduce(session, c.Guid);
            // Its mood and stance the same way (actor variables too; Calm / Standing are the defaults and need nothing).
            SendPose(session, c);
            // Story creatures can be clicked ("When a Luminary clicks this creature..."): flagged interactable, the
            // client asks for their interaction info (Props.SendInteractionInfo) and sends InteractRequest on use.
            if (c.Boss)
            {
                lock (bossesShown)
                {
                    if (!bossesShown.TryGetValue(session, out HashSet<ulong> shown))
                        bossesShown[session] = shown = new HashSet<ulong>();
                    shown.Add(c.Guid);
                }
                SendBossDisplay(session, c.Guid, true);
            }
            if (c.Story && Interactable(c))
            {
                var flagging = new DynamicInteractionFlagging();
                flagging.Guids.Add(c.Guid);
                session.EnqueueMessage(flagging);
            }
        }

        /// <summary>Takes a creature out of one player's view: the boss display off first when it was on.</summary>
        private static void RemoveFor(Player session, ulong guid)
        {
            bool boss;
            lock (bossesShown)
                boss = bossesShown.TryGetValue(session, out HashSet<ulong> shown) && shown.Remove(guid);
            if (boss)
                SendBossDisplay(session, guid, false);
            ForgetLife(session, guid);
            session.EnqueueMessage(EntityPackets.Remove(guid));
        }

        /// <summary>Deep story creatures some player has on screen (they think only then). Call inside the lock.</summary>
        private static IEnumerable<Creature> DeepStoryInView()
        {
            var seen = deepStorySent.Values.SelectMany(h => h).ToHashSet();
            return seen.Count == 0 ? Enumerable.Empty<Creature>()
                : regions.Values.SelectMany(r => r).Where(c => c.Story && c.Deep && seen.Contains(c.Guid));
        }

        /// <summary>
        /// Players who have this creature's region (and so the creature) on screen.
        /// </summary>
        private static List<Player> ViewersOf(Creature c)
        {
            lock (sync)
            {
                if (c.Cavern >= 0)
                    return cavernsSent.Where(s => s.Value.Contains(c.Cavern)).Select(s => s.Key).ToList();
                if (c.Deep)
                    return deepStorySent.Where(s => s.Value.Contains(c.Guid)).Select(s => s.Key).ToList();
                return sent.Where(s => s.Value.Contains(c.RegionKey)).Select(s => s.Key).ToList();
            }
        }

        /// <summary>
        /// Creatures within <paramref name="range"/> metres (horizontal) of a point.
        /// </summary>
        private static IEnumerable<Creature> Nearby(uint zone, Vector3 point, float range)
        {
            int r0x = (int)MathF.Floor((point.X - range - 30f) / RegionSize), r1x = (int)MathF.Floor((point.X + range + 30f) / RegionSize);
            int r0z = (int)MathF.Floor((point.Z - range - 30f) / RegionSize), r1z = (int)MathF.Floor((point.Z + range + 30f) / RegionSize);
            for (int rz = r0z; rz <= r1z; rz++)
                for (int rx = r0x; rx <= r1x; rx++)
                    foreach (Creature c in Region(zone, rx, rz))
                        if (Geometry.Flat(c.Position, point) <= range)
                            yield return c;
            uint land = zone == 0 ? Home : zone;
            foreach ((int index, Creature[] group) in cavernGroups)
                if (Caves.ZoneOf(index) == land)
                    foreach (Creature c in group)
                        if (Vector3.Distance(c.Position, point) <= range)
                            yield return c;
        }
    }
}

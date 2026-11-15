// Creatures.Story.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// Story-tool creatures (spawned by a site's spawners in Play Mode): finding, spawning, despawning, damage and healing,
// poses, walks, tactics, weapons, abilities, factions, focus, and the interact prompt.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        /// <summary>
        /// A story creature shows the interact prompt only with a "When a Luminary clicks this creature..." Link and when
        /// it isn't an enemy (11 May 2016, P5304: only creatures with an active interaction Link show it; P5305:
        /// enemy-faction creatures can't be interacted with).
        /// </summary>
        private static bool Interactable(Creature c)
            => c.Story && c.Faction != 0
                && (StoryTools.CreatureHasClickLink(c.Guid) || Npc.WorldNpcs.Owns(c.Guid));

        /// <summary>Whether a story creature can be clicked now (<see cref="Interactable(Creature)"/>).</summary>
        public static bool IsInteractable(ulong guid) => FindStory(guid) is Creature c && Interactable(c);

        /// <summary>Is this a story-tool creature (spawned by a site's spawner in Play Mode)?</summary>
        public static bool IsStory(ulong guid) => FindStory(guid) != null;

        private static Creature FindStory(ulong guid)
        {
            lock (sync)
                return regions.Values.SelectMany(r => r).FirstOrDefault(c => c.Guid == guid && c.Story);
        }

        /// <summary>
        /// The kind of creature a story spawner makes, before its health / damage % (<see cref="SpawnStory"/>): from the
        /// spawner's prop and name (<see cref="SpawnerKind"/>; else Slaug, Skeleton, Ogre / BOSS, Wolf, Deer / Stag, Caster,
        /// Patroller; kobold otherwise). Needs no live creature, so a Combat Node's settings can list the abilities of its
        /// linked spawner's creature in Edit Mode (<see cref="StoryAbilityNames"/>).
        /// </summary>
        private static Kind StoryKind(string spawnerName, uint propId)
        {
            string n = spawnerName ?? "";
            return SpawnerKind(n, propId) ?? (n.Contains("Slaug", StringComparison.OrdinalIgnoreCase) ? Slaug
                : n.Contains("Skeleton", StringComparison.OrdinalIgnoreCase) ? Skeleton
                : n.Contains("BOSS", StringComparison.Ordinal) || n.Contains("Ogre", StringComparison.OrdinalIgnoreCase)
                    || n.Contains("Giant", StringComparison.OrdinalIgnoreCase) ? Ogre
                : n.Contains("Wolf", StringComparison.OrdinalIgnoreCase) || n.Contains("Hound", StringComparison.OrdinalIgnoreCase) ? SpiritWolf
                : n.Contains("Deer", StringComparison.OrdinalIgnoreCase) || n.Contains("Stag", StringComparison.OrdinalIgnoreCase) ? Deer
                : n.Contains("Caster", StringComparison.OrdinalIgnoreCase) ? KoboldCaster
                : n.Contains("Patroller", StringComparison.OrdinalIgnoreCase) ? KoboldRunt
                : KoboldMelee);
        }

        /// <summary>
        /// A story-tool creature spawner's creature (StoryTools): the kind comes from the spawner's prop and name
        /// (<see cref="StoryKind"/>). It is not respawned by the camp clock. Returns its guid.
        /// </summary>
        /// <param name="healthPercent">The spawner's Health % Multiplier (2.14; only up: below 100 counts as 100).</param>
        /// <param name="damagePercent">The spawner's Damage % Multiplier (2.14; up or down).</param>
        /// <param name="weaponsEquipped">The spawner's "Spawn With Weapons Equipped" (row 40): it appears with its weapons
        /// equipped (<see cref="AnimNpcWeaponsEquipped"/>, sent with the spawn), else sheathed.</param>
        /// <param name="site">The build site (claim id) it belongs to: its navigation uses the site's grid (OPEN-LEADS L133).</param>
        /// <param name="yaw">
        /// The heading it appears with, and keeps as its home heading: its creature prop's placed rotation
        /// (<see cref="HeadingOf"/>). Since 2026-10-31 the prop is hidden while the site plays (Props.PlayModeVisibility),
        /// so the creature stands in for it; before, every story creature faced +Z under its turned prop. Live: a creature
        /// faces "the correct direction" at its spawn point (P4715) [I that it is the prop's].
        /// </param>
        public static ulong SpawnStory(uint zone, Vector3 at, string spawnerName, uint propId = 0, string displayName = null,
            float healthPercent = 100f, float damagePercent = 100f, bool weaponsEquipped = false, ulong site = 0, float? yaw = null)
        {
            string n = spawnerName ?? "";
            Kind kind = StoryKind(n, propId);
            // Health / damage % from the spawner (2.14): health never below the kind's, damage scaled either way.
            healthPercent = Math.Clamp(healthPercent, 100f, 500f);
            damagePercent = Math.Clamp(damagePercent, 25f, 300f);
            bool strengthChanged = healthPercent != 100f || damagePercent != 100f;
            if (strengthChanged)
                kind = kind with
                {
                    MaxHealth = (uint)Math.Round(kind.MaxHealth * healthPercent / 100f),
                    Damage = (uint)Math.Round(kind.Damage * damagePercent / 100f)
                };
            at.Y = TerrainHeights.HeightAt(at.X, at.Z, zone) is float ground && ground > at.Y - 2f && ground < at.Y + 2f ? ground : at.Y;
            int rx = (int)MathF.Floor(at.X / RegionSize), rz = (int)MathF.Floor(at.Z / RegionSize);
            long key = Pack(zone, rx, rz);
            Creature c;
            lock (sync)
            {
                Creature[] existing = Region(zone, rx, rz);
                // A free guid index (200-255) in the region; none left (56 story creatures in one 128 m region): no spawn,
                // its spawner keeps no creature (StoryTools checks for 0). .First() threw here, and the exception broke off
                // the spawner's Play Mode start or respawn (bughunt-combat.md B4).
                int free = Enumerable.Range(200, 56).FirstOrDefault(i => existing.All(m => (m.Guid & 0xFF) != (ulong)i));
                if (free == 0)
                {
                    log.Warn($"Story creature {spawnerName} at {at} on landscape {zone}: its region already holds 56 story creatures; not spawned.");
                    return 0;
                }
                byte index = (byte)free;
                c = new Creature
                {
                    Guid = GuidBase | ((ulong)key << 8) | index,
                    RegionKey = key,
                    Zone = zone,
                    TransientId = TransientIds.Next(),
                    Kind = kind,
                    Home = at,
                    Position = at,
                    Yaw = yaw ?? 0f,
                    HomeYaw = yaw,
                    Health = kind.MaxHealth,
                    NextWander = GameClock.UtcNow.AddSeconds(5),
                    Story = true,
                    Site = site,
                    DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName,
                    StrengthChanged = strengthChanged,
                    WeaponsEquipped = weaponsEquipped,
                    Boss = n.Contains("BOSS", StringComparison.Ordinal),
                    // A catapult can't walk: it fights where it stands unless its spawner says Do Nothing (StoryTactics).
                    Tactics = n.Contains("Catapult", StringComparison.OrdinalIgnoreCase) ? TacticsStationary : TacticsStandard,
                    // The dummy's first swing comes a moment after it appears.
                    NextSwing = GameClock.UtcNow.AddSeconds(2 + random.NextDouble() * 3),
                    Deep = TerrainHeights.DepthBelowGround(at, zone) > UndergroundDropDepth
                };
                regions[key] = existing.Append(c).ToArray();
            }
            foreach (Player s in ViewersOf(c))
                SendSpawn(s, c);
            return c.Guid;
        }

        /// <summary>Removes a story creature (despawn action, Play Mode off).</summary>
        public static void DespawnStory(ulong guid)
        {
            Creature c = FindStory(guid);
            if (c == null)
                return;
            foreach (Player s in ViewersOf(c))
                RemoveFor(s, c.Guid);
            Combat.BlockStance.Forget(c.Guid);
            lock (sync)
                c.State = State.Dead;
            RemoveFromRegion(c);
        }

        /// <summary>A story creature takes a share of its maximum health as damage (Damage Node); it may die of it.</summary>
        public static void DamageStory(ulong guid, float percent)
        {
            Creature c = FindStory(guid);
            if (c == null || c.State == State.Dead)
                return;
            uint damage = (uint)Math.Ceiling(c.Kind.MaxHealth * percent / 100f);
            bool dies;
            lock (sync)
            {
                c.Health = damage >= c.Health ? 0 : c.Health - damage;
                dies = c.Health == 0;
            }
            if (dies)
                Kill(c, null);
            else if (damage > 0)
                SendHitpoints(c, damage);   // viewers' health bars follow (as a hit does)
        }

        /// <summary>A story creature heals a share of its maximum health (a Damage Node with "Heal Instead"), up to its maximum.</summary>
        public static void HealStory(ulong guid, float percent)
        {
            Creature c = FindStory(guid);
            if (c == null || c.State == State.Dead)
                return;
            uint amount = (uint)Math.Ceiling(c.Kind.MaxHealth * percent / 100f);
            uint before;
            lock (sync)
            {
                before = c.Health;
                c.Health = (uint)Math.Min(c.Kind.MaxHealth, (long)c.Health + amount);
            }
            if (c.Health != before)
                SendHitpoints(c, 0);
        }

        /// <summary>A story creature plays an AnimationSelection (Story Node emote or stance), facing where it looks.</summary>
        public static void PlayStoryAnimation(ulong guid, uint animation)
        {
            Creature c = FindStory(guid);
            if (c != null && c.State != State.Dead)
                PlayAnim(c, animation, c.Position + new Vector3(MathF.Sin(c.Yaw), 0f, MathF.Cos(c.Yaw)));
        }

        /// <summary>The network defaults: Calm (Emote_Emotion 0) and Standing (Stance_Index 0).</summary>
        public const uint MoodCalm = 218, StanceStanding = 223;

        /// <summary>
        /// Keeps a story creature's mood and / or stance (null = unchanged) for players who see it later
        /// (<see cref="SendPose"/>); with <paramref name="play"/> the changed ones are also played now to those who see it
        /// (a respawn taking its spawner's saved pose; a Story Node plays them itself through PlayStoryAnimation).
        /// </summary>
        public static void StoryPose(ulong guid, uint? mood, uint? stance, bool play = false)
        {
            Creature c = FindStory(guid);
            if (c == null || c.State == State.Dead)
                return;
            lock (sync)
            {
                if (mood is uint m)
                    c.StoryMood = m == MoodCalm ? 0 : m;
                if (stance is uint s)
                    c.StoryStance = s == StanceStanding ? 0 : s;
            }
            if (!play)
                return;
            Vector3 ahead = c.Position + new Vector3(MathF.Sin(c.Yaw), 0f, MathF.Cos(c.Yaw));
            if (mood is uint playMood && playMood != MoodCalm && playMood != 0)
                PlayAnim(c, playMood, ahead);
            if (stance is uint playStance && playStance != StanceStanding && playStance != 0)
                PlayAnim(c, playStance, ahead);
        }

        /// <summary>
        /// A story creature's kept mood and stance to one player who newly sees it (spawn, full data): the selections set
        /// actor variables that live only in each client (as WeaponIdle, <see cref="SendSpawn"/>), so a later viewer would
        /// otherwise see the defaults. Mood first: Emote_Emotion colours the stance's idle (as StoryTools.Perform plays
        /// them). Nothing for a creature at the defaults (40 bytes each otherwise).
        /// </summary>
        private static void SendPose(Player session, Creature c)
        {
            if (!c.Story)
                return;
            if (c.StoryMood != 0)
                session.Send(PlayAnimMessage(c, c.StoryMood, Ahead(c)));
            if (c.StoryStance != 0)
                session.Send(PlayAnimMessage(c, c.StoryStance, Ahead(c)));
        }

        /// <summary>A story creature walks to a point (Travel Point); StoryTools.CreatureArrived(tag) when it gets there.</summary>
        public static void StoryWalk(ulong guid, Vector3 to, ulong tag)
        {
            Creature c = FindStory(guid);
            if (c == null || c.State == State.Dead)
                return;
            lock (sync)
            {
                c.WalkTo = to;
                c.WalkTag = tag;
                c.FocusAt = null;
                c.WanderTo = null;
                if (c.State != State.Chase)
                    c.State = State.Idle;
            }
        }

        /// <summary>
        /// Combat Tactics (EditableProperties row 31 `npc_spawner_ai_capability`, 0-2, text 577073; the three option
        /// texts 577230 Standard, 577231 Stationary, 577232 Do Nothing; value order inferred from the text order).
        /// </summary>
        public const int TacticsStandard = 0, TacticsStationary = 1, TacticsNothing = 2;

        /// <summary>A story creature's Combat Tactics (see <see cref="TacticsStandard"/>).</summary>
        public static void StoryTactics(ulong guid, int tactics)
        {
            Creature c = FindStory(guid);
            if (c != null)
                lock (sync)
                {
                    c.Tactics = tactics;
                    if (tactics == TacticsNothing && c.State == State.Chase)
                    {
                        c.State = State.Return;
                        c.Target = null;
                        c.Foe = null;
                        c.Anchor = null;
                    }
                }
        }

        /// <summary>
        /// A story creature equips (draws) or sheathes its weapons (<see cref="AnimNpcWeaponsEquipped"/> /
        /// <see cref="AnimNpcWeaponsSheathed"/>), facing where it looks. Only a real change goes out: one AbilityPlayAnim
        /// (40 bytes) to the players who see it. False when nothing changed (or no such living creature).
        /// </summary>
        public static bool StoryWeapons(ulong guid, bool equipped)
        {
            Creature c = FindStory(guid);
            if (c == null || c.State == State.Dead)
                return false;
            lock (sync)
            {
                if (c.WeaponsEquipped == equipped)
                    return false;
                c.WeaponsEquipped = equipped;
            }
            PlayAnim(c, equipped ? AnimNpcWeaponsEquipped : AnimNpcWeaponsSheathed, c.Position + new Vector3(MathF.Sin(c.Yaw), 0f, MathF.Cos(c.Yaw)));
            // The weapon model too, when it has one (CreatureWeapons): in the hand when Equipped, gone when Sheathed.
            SendWeapon(c);
            return true;
        }

        /// <summary>Whether a story exploder damages terrain (its spawner's row 105).</summary>
        public static void StoryDamagesTerrain(ulong guid, bool on)
        {
            Creature c = FindStory(guid);
            if (c != null)
                lock (sync)
                    c.DamagesTerrain = on;
        }

        /// <summary>
        /// How many abilities a story creature has for a Combat Node's "perform Ability N" (P6152: a list of the
        /// creature's abilities): the creature prop's list (<see cref="Combat.CreatureAbilities.Sets"/>, from the
        /// wiki's creature pages
        /// and the client's texts, e.g. Barren Grunt 4: Slashing Blade 1-3 and Blade Lunge), at most the six actions the
        /// node has (577213-577216, 577243, 577244). A creature with no known list (spawner-name kinds: "Barren Melee"...)
        /// has its one attack (melee swing, spit, spore cloud or the blast), a Target Dummy none (L19).
        /// </summary>
        public static int StoryAbilityCount(ulong guid)
            => FindStory(guid) is Creature c ? AbilityCount(c.Kind) : 0;

        /// <summary>The <see cref="StoryAbilityCount"/> rule for a kind.</summary>
        private static int AbilityCount(Kind kind)
        {
            if (kind == null || kind.Style == Behaviour.Dummy || kind.Damage == 0 && kind.Style != Behaviour.Exploder)
                return 0;
            return Combat.CreatureAbilities.Of(kind.Name) is { } set ? Math.Min(set.Length, StoryTools.CombatAbilityActions.Length) : 1;
        }

        /// <summary>"Basic Attack" (565568): the one ability of a creature with no known list (as the player weapons' basic attack).</summary>
        public const uint BasicAttackText = 565568;

        /// <summary>
        /// The abilities of the creature a story spawner (prop <paramref name="propId"/>, PropDefs name
        /// <paramref name="spawnerName"/>) makes, in Combat Node order ("Ability 1" first), as name text ids, from the kind
        /// alone (no live creature needed: Edit Mode). Same count as <see cref="StoryAbilityCount"/>: the kind's list
        /// (<see cref="Combat.CreatureAbilities.Sets"/>, e.g. Barren Grunt 572981 / 577262 / 577263 / 572982 = Slashing
        /// Blade 1-3, Blade Lunge), else one <see cref="BasicAttackText"/>; none for a Target Dummy or a harmless kind. A 0
        /// entry is the nameless shield block (<see cref="Combat.CreatureAbilities.Role.Block"/>).
        /// </summary>
        public static uint[] StoryAbilityNames(uint propId, string spawnerName)
        {
            Kind kind = StoryKind(spawnerName, propId);
            int count = AbilityCount(kind);
            Combat.CreatureAbilities.Ability[] set = Combat.CreatureAbilities.Of(kind.Name);
            return Enumerable.Range(0, count).Select(i => set != null ? set[i].Name : BasicAttackText).ToArray();
        }

        /// <summary>
        /// How many abilities the creature of a story spawner prop has (<see cref="StoryAbilityNames"/>; the Combat Node's
        /// "perform Ability N" actions in Edit Mode).
        /// </summary>
        public static int StoryAbilityCount(uint propId, string spawnerName) => AbilityCount(StoryKind(spawnerName, propId));

        /// <summary>
        /// A Combat Node made a story creature use ability <paramref name="n"/> now (TASKS 2.7, audit #55a). The ability is
        /// the creature's Nth (<see cref="Combat.CreatureAbilities"/>):
        /// <list type="bullet">
        /// <item>an attack (ranked or special): it turns on <paramref name="target"/> (the triggering player) or keeps its
        ///   current target, and that ability is its next attack, on its next AI step without waiting for its attack
        ///   interval (range, Combat Tactics movement and the ally rules still apply);</item>
        /// <item>Rejuvenate: a heal for its side now (the healers' heal, TryHeal), when someone is hurt;</item>
        /// <item>the shield block: immune to damage for <see cref="Combat.CreatureAbilities.BlockTime"/> [I];</item>
        /// <item>an exploder goes off (Grow-splode Dud: harmlessly [I]).</item>
        /// </list>
        /// A creature with no known list has one ability, its attack. False when it can't (no such ability, dead, nobody to
        /// attack, nobody to heal).
        /// </summary>
        public static bool StoryUseAbility(ulong guid, int n, Player target)
        {
            Creature c = FindStory(guid);
            if (c == null || n < 1 || n > StoryAbilityCount(guid))
                return false;
            Combat.CreatureAbilities.Ability ability = Combat.CreatureAbilities.Get(c.Kind.Name, n);
            if (ability?.Role == Combat.CreatureAbilities.Role.Heal)
            {
                if (!Alive(c))
                    return false;
                c.NextHeal = default;
                return TryHeal(c, GameClock.UtcNow);
            }
            bool engaged = false;
            lock (sync)
            {
                if (!Alive(c))
                    return false;
                if (c.Kind.Style == Behaviour.Exploder)
                {
                    c.Dud = ability?.Role == Combat.CreatureAbilities.Role.Fizzle;
                    // Already armed or detonating: leave the fuse; Dud applies on detonate if set before arm.
                    if (c.FuseAt != default)
                        return true;
                    ArmExploder(c, null, Ahead(c), GameClock.UtcNow);
                    return true;
                }
                if (ability?.Role == Combat.CreatureAbilities.Role.Block)
                    c.ShieldUntil = GameClock.UtcNow + Combat.CreatureAbilities.BlockTime;
            }
            if (ability?.Role == Combat.CreatureAbilities.Role.Block)
            {
                // The other clients see the shield (entity state bit 45 + a 360° Block effect): their sweeps stop on it,
                // as the server lets no damage through (Combat.BlockStance).
                Combat.BlockStance.CreatureBlocked(c.Guid, Combat.CreatureAbilities.BlockTime);
                return true;
            }
            lock (sync)
            {
                if (!Alive(c))
                    return false;
                if (target != null && target.ZoneId == c.Zone && c.Faction != FactionAlly)
                {
                    engaged = c.State != State.Chase;
                    c.State = State.Chase;
                    c.Target = target;
                    c.Foe = null;
                    c.Anchor ??= AnchorOf(c);
                }
                else if (c.State != State.Chase)
                    return false;
                c.Pending = ability;
                c.NextAttack = GameClock.UtcNow;
            }
            if (engaged)
                StoryTools.CreatureCombat(c.Guid, true);
            return true;
        }

        /// <summary>A story creature's current faction (0 enemy, 1 neutral, 2 ally), or -1 when it isn't a live story creature.</summary>
        public static int StoryFactionOf(ulong guid)
        {
            Creature c = guid == 0 ? null : FindStory(guid);
            if (c == null)
                return -1;
            lock (sync)
                return c.Faction;
        }

        /// <summary>A story creature's faction: 0 enemy, 1 neutral, 2 ally (the last two leave players alone).</summary>
        public static void StoryFaction(ulong guid, int faction)
        {
            Creature c = FindStory(guid);
            if (c == null)
                return;
            bool was, changed;
            lock (sync)
            {
                was = Interactable(c);
                // A new side: old grudges go (a neutral forgets who provoked it); its current fight is re-checked on the
                // next AI step (MayFight / FoeValid) and ends if the new faction wouldn't have it.
                if (c.Faction != faction)
                    c.Threat.Clear();
                changed = c.Faction != faction;
                c.Faction = faction;
            }
            // Its viewers' clients learn the new side (nameplate colour, hostility; OPEN-LEADS L98). The full-data reply
            // (SendFull) can't carry it again — the client applies that only once per entity — so this is SetDisposition
            // (18 bytes), sent only on a real change and only to the players who have the creature. A viewer that hasn't
            // asked for the full data yet gets the new value in that reply too.
            if (changed)
            {
                var disposition = new PlayerUpdateSetDisposition { Guid = c.Guid, Disposition = DispositionOf(c) };
                ViewersOf(c).EnqueueToAll(disposition);
            }
            // Turned friendly with a click Link: its viewers may now interact (flagged; they ask for its info).
            if (!was && Interactable(c))
            {
                var flagging = new DynamicInteractionFlagging();
                flagging.Guids.Add(c.Guid);
                ViewersOf(c).EnqueueToAll(flagging);
            }
        }

        /// <summary>A story creature looks at a point and stands still (null: back to wandering).</summary>
        public static void StoryFocus(ulong guid, Vector3? at)
        {
            Creature c = FindStory(guid);
            if (c == null)
                return;
            lock (sync)
            {
                c.FocusAt = at;
                c.WanderTo = null;
            }
            if (at is Vector3 p)
            {
                Face(c, p);
                SendMovement(c);
            }
        }

        /// <summary>A story creature's name ("Slaug"), or null when it's gone.</summary>
        public static string StoryName(ulong guid) => FindStory(guid) is Creature c ? c.DisplayName ?? c.Kind.Name : null;

        /// <summary>Where a story creature is (null when gone).</summary>
        public static Vector3? StoryPosition(ulong guid) => FindStory(guid)?.Position;
    }
}

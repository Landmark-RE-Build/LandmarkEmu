namespace LandmarkEmulator.WorldServer.Game.Npc
{
    /// <summary>
    /// Hostile creatures. The client ships their models (Models.txt Char_Biped_Kobold_*, wolves, golems) but no
    /// creature definitions (those were server data), so the server defines them, spawns them as lightweight NPCs
    /// (PlayerUpdate 0x59), moves them (Position 0x7F with a full type-0 movement body in the remote frame), and runs
    /// their AI and combat:
    /// - as at launch (wiki "Monsters (PvE)": on the surface only Fiery Mushrooms, every other monster in caves), the
    /// surface gets only Fiery Fungus, seeded per <see cref="RegionSize"/> region of land; the Chaos
    ///   Caverns (every cave landscape's underground caverns, <see cref="Caves.Caverns"/>) each hold a group of the cave
    ///   biome's Chomper and Slaug variants, an Abomination and Fiery Fungus, streamed by 3D distance;
    /// - behaviours: Chompers are stationary (spore cloud in reach), Abominations keep their distance and spit, Fiery
    ///   Fungus inflates when a player comes close and explodes in fire, the rest chase and hit;
    /// - players are sent only creatures within <see cref="ViewRange"/>; movement goes only to players in range, at
    ///   most <see cref="AiHz"/> times a second and only while the creature moves;
    /// - a creature attacks players who come within <see cref="AggroRange"/>, chases, hits in melee, and returns home
    ///   (healed) past <see cref="LeashRange"/>;
    /// - cavern and outpost creatures walk around cave rock and ruin walls, surface ones (off build sites) around cliffs
    ///   (<see cref="Walk"/>, <see cref="Pathing"/>, TASKS 6.61): straight when the line is clear, else along a path;
    /// - weapon swings (casts not tied to a tool) hit the creature at the aim point; hit points show through
    ///   PlayerUpdate 0x03 UpdateHitpoints; at 0 it despawns, drops loot to the killer and respawns later.
    /// </summary>
    public static partial class Creatures
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        private const float RegionSize = 128f;
        private const float ViewRange = 120f, DropRange = 160f;
        private const float AggroRange = 12f, LeashRange = 40f, AttackRange = 2.5f;
        /// <summary>Passive animals (no damage, e.g. deer) bolt when a player comes this close or hits them, and run
        /// until <see cref="SafeRange"/> away.</summary>
        private const float SkittishRange = 8f, SafeRange = 22f;
        /// <summary>Most height difference a melee hit reaches across.</summary>
        private const float MaxReachHeight = 3f;
        private const float RunSpeed = 5f, WanderSpeed = 1.5f;
        private const int AiHz = 5;
        private static readonly TimeSpan AttackInterval = TimeSpan.FromSeconds(2);
        private static readonly TimeSpan RespawnTime = TimeSpan.FromMinutes(3);
        private const ulong GuidBase = EntityGuids.Creature;

        /// <summary>
        /// How a kind fights. <see cref="Exploder"/>: Fiery Fungus and the Proximity Mines (<see cref="Kind.Mine"/>), set off
        /// by approach or a hit (<see cref="ThinkFungus"/>). <see cref="Dummy"/>: the Target Dummy, which only stands and
        /// swings (<see cref="ThinkDummy"/>).
        /// </summary>
        /// <see cref="Siege"/>: the Highfall Catapult, a war machine that never moves or turns and lobs rocks at distant
        /// targets in front of it (<see cref="ThinkSiege"/>, TASKS 3.13).
        private enum Behaviour { Melee, Stationary, Ranged, Exploder, Dummy, Siege }

        /// <summary>
        /// A creature kind. <paramref name="LootKey"/> indexes <see cref="ContentTables"/> kill loot
        /// (<c>loot/creature-kills.json</c>); <c>none</c> / empty = no bag rolls.
        /// <paramref name="Mine"/>: an Exploder that is a Proximity Mine (or the Vine Trap, which the prop dump files as
        /// "hazard: proximity mine"): its own warning / blast effects, a knock-down, no loot, no fungus goals.
        /// <paramref name="Healer"/>: heals hurt creatures of its own side between attacks and otherwise fights as a ranged
        /// caster that follows its target (TASKS 6.21, P4696; <see cref="TryHeal"/>). <paramref name="Prop"/>: the creature
        /// prop (spawner) it was made from, 0 for the world's own kinds: its weapon (<see cref="CreatureWeapons"/>) is per prop.
        /// </summary>
        private sealed record Kind(string Name, uint Model, uint MaxHealth, uint Damage, string LootKey,
            Behaviour Style = Behaviour.Melee, bool Mine = false, bool Healer = false, uint Projectile = 0, uint Prop = 0);

        // ---- Chaos Caverns and surface monsters (launch, wiki "Monsters (PvE)"). Models come from the creature props
        // (prop dump), names from the props' own biome variants; health, damage and loot are ours (server data on live).
        private const uint MonsterEssence = 3682;

        private static readonly Dictionary<uint, (Kind, Kind)> cavernKinds = new();

        /// <summary>Reach of the stationary spore cloud, the ranged spit, and the fungus fuse / blast.</summary>
        private const float SporeReach = 7f, SpitRange = 16f, SpitKeepAway = 6f, FuseRange = 3.5f, BlastRadius = 5f;
        /// <summary>
        /// Fiery Fungus starts Agro Sequence1 (Stand_Break → AttackIdle swell) at this range so AttackIdle is already
        /// playing when the <see cref="FuseRange"/> fuse + 10918 boom begin. Sequence Breaks alone eat the whole 1.5 s fuse.
        /// </summary>
        private const float FungusSwellRange = 10f;
        /// <summary>
        /// Fuse matches <see cref="FungusExplosion"/>'s boom trigger (1.5 s). Linger covers that composite's
        /// material tail (ends at 3.0 s from arm = 1.5 s after detonate).
        /// </summary>
        private static readonly TimeSpan FuseTime = TimeSpan.FromSeconds(1.5), BlastLinger = TimeSpan.FromSeconds(1.5);
        /// <summary>Grow-splode Dud composite: buildup then fizzle (no boom); longer than <see cref="FuseTime"/>.</summary>
        private static readonly TimeSpan DudFuseTime = TimeSpan.FromSeconds(2.0);
        /// <summary>Composite effects (ActorCompositeEffectDefinitions): the monsters' own attacks.</summary>
        private const uint FungusExplosion = 10918, FungusImpact = 10922, FungusDud = 11629,
            ChomperSporeRelease = 11676, ChomperSporeImpact = 11611,
            AbominationSpitRelease = 11627, AbominationSpitImpact = 11625;

        /// <summary>
        /// Proximity Mine composites (0.695 ActorCompositeEffectDefinitions): 11380
        /// PFX_Combat_Misc_Explosives_ProximityMine_Warning1 when it arms, 11342 PFX_Combat_Fire_Generic_Explosion_Landmine
        /// when it goes off. (Warning2 / Warning3, 11381 / 11382, are unused: when live escalated them is unknown.)
        /// </summary>
        private const uint MineWarning = 11380, MineExplosion = 11342;

        /// <summary>A creature's melee hit landing on another creature: the generic slash impact (HitEffects "Generic").</summary>
        private const uint CreatureMeleeImpact = 11670;

        // ---- Combat hardware (PropCategory 121 "Combat Hardware" under 98 "Creatures": 2890, 1220, 2941) --------------

        /// <summary>
        /// Target Dummy 2890 ("landmark_v2: spawner: default: invuln: hazard: target dummy", model 1708 mannequin) and its
        /// ruin-template twin 2993. Hotfix 11 May 2016 (P5275 / P5433): it stands in place and swings its sword now and
        /// then, deals no damage and is ignored by enemy NPCs; 13 May (P5445): it can be attacked and "killed".
        /// </summary>
        public const uint TargetDummyProp = 2890, RuinTargetDummyProp = 2993;

        /// <summary>
        /// Proximity Mine 1220 ("landmark_v2: spawner: promo: hazard: proximity mine", model 1036) and its ruin twin 2991;
        /// the Vine Trap 2932 / 2994, whose dump description is "spawner: promo: small: hazard: proximity mine: fire".
        /// Hotfix 11 May 2016 (P5269): on a build site, mines count as creatures, with the faction and respawn settings
        /// of other creatures that don't path, such as fiery fungi; item text: it "detonates when
        /// unsuspecting individuals approach it, dealing damage and knocking them down".
        /// </summary>
        public const uint ProximityMineProp = 1220, RuinProximityMineProp = 2991, VineTrapProp = 2932, RuinVineTrapProp = 2994;

        /// <summary>The Target Dummy's hit points, and the quiet time after which it mends to full (ours).</summary>
        private const uint DummyHealth = 2000;
        private static readonly TimeSpan DummyMend = TimeSpan.FromSeconds(10);

        /// <summary>A mine's hit points (any hit sets it off) and blast damage (ours; a Fiery Fungus does 180).</summary>
        private const uint MineHealth = 100, MineDamage = 150;

        /// <summary>How often an idle story creature looks for a creature of the opposing faction (6.20; ours).</summary>
        private static readonly TimeSpan FoeScanInterval = TimeSpan.FromSeconds(1);

        // The world's own kinds by dev name, from the definition kind creature-kinds (their sources in its notes). The
        // named ones stay as lookups for the story spawners' name matches and the dev command's default.
        private static Kind KoboldRunt => kindsByName["runt"];
        private static Kind KoboldMelee => kindsByName["kobold"];
        private static Kind KoboldCaster => kindsByName["shaman"];
        private static Kind Skeleton => kindsByName["skeleton"];
        private static Kind Slaug => kindsByName["slaug"];
        private static Kind Ogre => kindsByName["ogre"];
        private static Kind SpiritWolf => kindsByName["wolf"];
        private static Kind Deer => kindsByName["deer"];

        /// <summary>
        /// Creature kinds by dev name (dev command "creature"), matched ignoring case: the definition kind creature-kinds
        /// (data/definitions/npc/creature-kinds.json, <see cref="Defs.CreatureKinds"/>; until step S6 of the rework a table
        /// here, its comments now in the file's notes), plain melee kinds, read once per definition snapshot.
        /// </summary>
        private static Dictionary<string, Kind> kindsByName => DefinitionStore.Derived("L10.Creatures.kindsByName", () => Defs.CreatureKinds.InOrder
            .ToDictionary(k => k.Id, k => new Kind(k.Name, k.Model, k.MaxHealth, k.Damage, k.LootKey), StringComparer.OrdinalIgnoreCase));

        /// <summary>
        /// Named <c>creature &lt;kind&gt;</c> aliases built on first use (<see cref="DevKind"/>), for the admin menu: the
        /// definition kind creature-dev-kinds (data/definitions/npc/creature-dev-kinds.json, <see cref="Defs.CreatureDevKinds"/>;
        /// until step S6 of the rework a table here), in its order, read once per definition snapshot. Spawner props via
        /// <c>p&lt;id&gt;</c> stay on Any command (too many to list).
        /// </summary>
        private static (string Id, string Name)[] namedDevKinds => DefinitionStore.Derived("L10.Creatures.namedDevKinds",
            () => Defs.CreatureDevKinds.InOrder.Select(k => (k.Id, k.Name)).ToArray());

        private enum State { Idle, Chase, Return, Dead, Flee }

        /// <summary>
        /// One creature. Its guid, transient id, landscape, position (local frame), facing, velocity and last-step flag are
        /// the <see cref="NpcEntity"/> fields (step P7 of the rework); the entity faces read the fields below.
        /// </summary>
        private sealed class Creature : NpcEntity, ILiving, ISpawnable
        {
            public override EntityKind EntityKind => EntityKind.Creature;
            uint ILiving.Health => Health;
            uint ILiving.MaxHealth => Kind.MaxHealth;
            bool ILiving.IsDead => State == State.Dead;
            IWritable ISpawnable.BuildLightweight() => BuildSpawn(this);
            IWritable ISpawnable.BuildFull() => BuildFull(this);

            /// <summary>
            /// The surface region whose array holds it (<see cref="regions"/>; unused for cavern creatures): fixed at creation.
            /// <see cref="Home"/> can move (a story walk's Travel Point becomes its home), so the region is never worked out
            /// from it again: <see cref="ViewersOf"/> and <see cref="RemoveFromRegion"/> use this key (bughunt-combat.md B4).
            /// </summary>
            public long RegionKey;
            public Kind Kind;
            public Vector3 Home;
            public uint Health;
            public State State;
            public Player Target;
            public DateTime NextAttack;
            public DateTime RespawnAt;
            public Vector3? WanderTo;
            public DateTime NextWander;
            public bool Moved;
            /// <summary>Spawned by a story-tool creature spawner: removed when it dies (StoryTools respawns it).</summary>
            public bool Story;
            /// <summary>A story spawner's boss ("... BOSS ..." spawners): shown with the client's boss display.</summary>
            public bool Boss;
            /// <summary>
            /// A story creature's shown name when its spawner was renamed (TASKS 6.30; P4227: right-clicking a creature
            /// gives more options, its name among them); null = the kind's name. Display only: kill goals and logs
            /// still use <see cref="Kind"/>.
            /// </summary>
            public string DisplayName;
            /// <summary>Story faction: 0 enemy (attacks), 1 neutral, 2 ally (neither attacks players).</summary>
            public int Faction;
            /// <summary>
            /// A story spawner's Combat Tactics (row 31): <see cref="TacticsStandard"/>, <see cref="TacticsStationary"/>
            /// (fights where it stands) or <see cref="TacticsNothing"/> (never fights).
            /// </summary>
            public int Tactics;
            /// <summary>Damage taken per player since it last calmed down: it attacks the highest (P3651).</summary>
            public readonly Dictionary<Player, uint> Threat = new();
            /// <summary>
            /// A story creature on a site deep underground (a cave build site): surface regions aren't streamed down there,
            /// so it is shown by 3D distance like a cavern group (<see cref="deepStorySent"/>).
            /// </summary>
            public bool Deep;
            /// <summary>
            /// A story creature's build site (claim id; 0 = none): its navigation walks on the site's grid of player builds and
            /// props (Pathing.SiteReady, OPEN-LEADS L133).
            /// </summary>
            public ulong Site;
            /// <summary>
            /// A story exploder's spawner "Damages Terrain" (row 105 npc_abilities_damage_terrain, default 1; set by
            /// <see cref="StoryDamagesTerrain"/>).
            /// </summary>
            public bool DamagesTerrain = true;
            /// <summary>
            /// A story creature's weapon visuals: true = Equipped (weapon-ready idle, AnimationSelection
            /// <see cref="AnimNpcWeaponsEquipped"/>), false = Sheathed (the network's default; <see cref="StoryWeapons"/>).
            /// </summary>
            public bool WeaponsEquipped;
            /// <summary>
            /// A story creature's mood and stance (the Story Node selections it last played: mood 218-221 sets the actor's
            /// Emote_Emotion, stance 223 / 224 / 246 / 248 / 250 / 251 / 351 / 480 its Stance_Index, AnimationSelectionVariables
            /// [P]); 0 = the network's default (Calm = Emotion 0, Standing = Stance 0). Kept so a player who sees the creature
            /// later gets them too (<see cref="SendPose"/>; 7 Jun 2016: creature moods and stances are kept between
            /// sessions and site visits).
            /// </summary>
            public uint StoryMood, StoryStance;
            /// <summary>
            /// Dev "creatureweapon": a weapon set on this creature by hand (<see cref="WeaponOverridden"/>; null = none),
            /// in place of its kind's (<see cref="CreatureWeapons.ForModel"/>).
            /// </summary>
            public CreatureWeapons.Weapon WeaponOverride;
            public bool WeaponOverridden;
            /// <summary>
            /// A story creature whose spawner changed its health or damage (TASKS 2.14): it drops no loot (P6429: so
            /// nobody farms crowds of weakened enemies); kills still count.
            /// </summary>
            public bool StrengthChanged;
            /// <summary>Walking to a Travel Point (story); <see cref="WalkTag"/> is the point, told on arrival.</summary>
            public Vector3? WalkTo;
            public ulong WalkTag;
            /// <summary>Looking at a point (Focus Node): it stands still facing it.</summary>
            public Vector3? FocusAt;
            /// <summary>The Chaos Cavern it lives in (index into <see cref="Caves.Caverns"/>), −1 on the surface.</summary>
            public int Cavern = -1;
            /// <summary>
            /// Homemade melee combo stage (0–2): picks NPC Enter/Release AttackIndex 0 / 1 / 2 (357/360, 356/361, 358/362).
            /// </summary>
            public byte AttackCombo;
            /// <summary>A Fiery Fungus's fuse: it explodes at this time.</summary>
            public DateTime FuseAt;
            /// <summary>Fiery Fungus already got WeaponIdle 1 (Agro Sequence1) for an approaching player.</summary>
            public bool FungusAgro;
            /// <summary>An exploded fungus stays visible until this time (its blast plays on it), then goes.</summary>
            public DateTime RemoveAt;
            /// <summary>
            /// The creature it fights (story creatures only, 6.20): an ally's enemy or an enemy's ally. While set it wins
            /// over <see cref="Target"/>.
            /// </summary>
            public Creature Foe;
            /// <summary>Where the current fight started from: the leash is measured from here (home, or the spot a
            /// scripted walk was interrupted at). Null out of combat (then <see cref="Home"/>).</summary>
            public Vector3? Anchor;
            /// <summary>When an idle story creature next looks for a foe (<see cref="FoeScanInterval"/>).</summary>
            public DateTime NextFoeScan;
            /// <summary>Target Dummy: its next swing; when it was last hurt (it mends after <see cref="DummyMend"/>).</summary>
            public DateTime NextSwing, LastHurt;
            /// <summary>
            /// The heading it had when it appeared at <see cref="Home"/> (taken on its first AI step, before it can move, or
            /// when a story walk makes a new home): a creature back home faces this way again (P4715) and respawns facing it.
            /// A siege engine's is its placed prop's rotation (<see cref="PlacedHeading"/>).
            /// </summary>
            public float? HomeYaw;
            /// <summary>Siege engine: where its rock in flight will land and when (default: none in flight).</summary>
            public Vector3 ShotAt;
            public DateTime ShotLandsAt;
            /// <summary>The client projectile of the rock in flight (Projectiles 0xEE), 0 = none.</summary>
            public uint ShotProjectile;
            /// <summary>Healer: when it may heal next (<see cref="HealInterval"/>).</summary>
            public DateTime NextHeal;
            /// <summary>
            /// The ability a Combat Node asked for ("perform Ability N", <see cref="StoryUseAbility"/>): its next attack is
            /// this one (name in the combat spam, damage by rank) instead of its basic attack. Null: the basic one.
            /// </summary>
            public Combat.CreatureAbilities.Ability Pending;
            /// <summary>A shield block (<see cref="Combat.CreatureAbilities.Role.Block"/>): no damage is taken until then.</summary>
            public DateTime ShieldUntil;
            /// <summary>A fungus told to use its "Grow-splode Dud": the next blast harms nobody (ThinkFungus).</summary>
            public bool Dud;
            /// <summary>Siege engine: it stays in combat until then (renewed while it has a target, <see cref="SiegeCalm"/>).</summary>
            public DateTime BusyUntil;
            /// <summary>
            /// Its way around obstacles (<see cref="Walk"/>, TASKS 6.61): the waypoints (<see cref="PathIndex"/> is the next),
            /// the goal they were searched for, whether they end short of it (unreachable: <see cref="PathPartial"/>), the
            /// search in flight and when it may search again. Null while it walks straight.
            /// </summary>
            public List<Vector3> Path;
            public int PathIndex;
            public Vector3 PathGoal;
            public bool PathPartial;
            public Pathing.PathRequest PathQuery;
            public DateTime NextPathQuery;
            /// <summary>A story creature's next "path around" log line (at most one per <see cref="PathLogInterval"/>).</summary>
            public DateTime NextPathLog;
            /// <summary>Spits so far: every other one is the triple spread (<see cref="Spit"/>).</summary>
            public int Spits;
        }

        /// <summary>The Chaos Caverns' groups by cavern index, made on first approach.</summary>
        private static readonly Dictionary<int, Creature[]> cavernGroups = new();
        /// <summary>The caverns whose group each player has on screen.</summary>
        private static readonly Dictionary<Player, HashSet<int>> cavernsSent = new();
        /// <summary>The deep story creatures (<see cref="Creature.Deep"/>) each player has on screen.</summary>
        private static readonly Dictionary<Player, HashSet<ulong>> deepStorySent = new();

        private static readonly object sync = new();
        private static readonly Dictionary<long, Creature[]> regions = new();
        private static readonly Dictionary<Player, HashSet<long>> sent = new();
        private static Random random => GameRandom.Shared;
        private static DateTime nextTick = DateTime.MinValue;
        private static DateTime nextStream = DateTime.MinValue;

        /// <summary>Server tick: streaming once a second, AI at <see cref="AiHz"/>.</summary>
        public static void Update()
        {
            if (!TerrainHeights.Loaded)
                return;
            DateTime now = GameClock.UtcNow;
            List<Player> players = PlayerManager.Snapshot();
            if (now >= nextStream)
            {
                nextStream = now.AddSeconds(1);
                foreach (Player session in players)
                    Stream(session);
            }
            ResolveShots(now);
            if (now < nextTick)
                return;
            float dt = 1f / AiHz;
            nextTick = now.AddSeconds(dt);
            List<Creature> active;
            lock (sync)
                active = sent.Values.SelectMany(h => h).Distinct().Where(regions.ContainsKey)
                    .SelectMany(k => regions[k])
                    .Concat(cavernsSent.Values.SelectMany(h => h).Distinct().Where(cavernGroups.ContainsKey).SelectMany(i => cavernGroups[i]))
                    .Concat(DeepStoryInView())
                    .Distinct().ToList();
            // One creature's step that throws must not stop every other creature's this tick (and every tick after, while
            // it keeps throwing): the step runs story Links synchronously (StoryTools.CreatureCombat / CreatureArrived /
            // CreatureDied through a kill), any of whose actions can fail (bughunt-combat.md B10).
            foreach (Creature c in active)
            {
                try
                {
                    Think(c, players, now, dt);
                }
                catch (Exception e)
                {
                    thinkFailures++;
                    if (now >= nextThinkFailureLog)
                    {
                        nextThinkFailureLog = now.AddSeconds(30);
                        log.Error(e, $"AI step of {c.Kind?.Name} 0x{c.Guid:X} failed ({thinkFailures} failed step(s) so far); the other creatures go on.");
                    }
                }
            }
        }

        private static long thinkFailures;
        private static DateTime nextThinkFailureLog;

        // ---- Navigation (Pathing, TASKS 6.61) -------------------------------------------------------------------------

        /// <summary>A goal must move this far (m), or a quarter of the way to it, before its path is searched again.</summary>
        private const float RepathDistance = 2f;
        /// <summary>At most one path search per creature this often; a search not answered in time is given up.</summary>
        private static readonly TimeSpan RepathInterval = TimeSpan.FromSeconds(1), PathQueryTimeout = TimeSpan.FromSeconds(5);

        /// <summary>A story creature logs its path around obstacles at most this often (test evidence, L133).</summary>
        private static readonly TimeSpan PathLogInterval = TimeSpan.FromSeconds(5);

        private static Dictionary<ulong, Creature> byGuid = new();

        /// <summary>A spit in flight: who threw it, at whom, from where to where, and when it lands.</summary>
        private sealed class Shot
        {
            public Creature From;
            public Player Player;
            public Creature Foe;
            public Vector3 Origin, Aim;
            public DateTime Arrive;
            /// <summary>The client projectile drawing it (Projectiles 0xEE).</summary>
            public uint ProjectileId;
            /// <summary>The impact composite where it lands (the Abomination's spit, else the projectile row's own).</summary>
            public uint Impact = AbominationSpitImpact;
            /// <summary>The ability thrown (name and damage by rank; null = the plain spit).</summary>
            public Combat.CreatureAbilities.Ability Ability;
        }

        private static readonly List<Shot> shots = new();

        /// <summary>
        /// Projectile rows of the outpost archers and casters, by affinity (the 2016 affinity arrows and bolts, rows named by
        /// their trail effects; trace/0695/agent-l138-c1.md, OPEN-LEADS L157): speed and impact (COLLISIONEFFECT_ID, which
        /// the client doesn't play itself, L156) of each [P rows]. The creature's affinity comes from its name (Fireshot,
        /// Frostshot, Flamemage, Stormmancer, Lightbringer ...) [I].
        /// </summary>
        private static readonly Dictionary<uint, (float Speed, uint Impact)> creatureShots = new()
        {
            [85] = (80f, 11660), [86] = (80f, 11707), [87] = (80f, 11411), [88] = (80f, 11700), [89] = (80f, 11704),
            [90] = (80f, 11964), [91] = (80f, 11702), [92] = (80f, 11698),
            [94] = (40f, 11694), [95] = (40f, 11649), [96] = (40f, 11701), [97] = (40f, 10114), [98] = (40f, 11681),
            [100] = (40f, 11693), [109] = (40f, 11285)
        };

        /// <summary>Spawn control mode for creatures (see <see cref="PlayerUpdateAddLightweightNpc.ControlMode"/>): 2 =
        /// follow the server's positions like a remote player. Dev "npcmode" changes it for later spawns.</summary>
        public static sbyte ControlMode { get; set; } = 2;

        /// <summary>The bosses each player has been shown with the boss display (to switch off before removal).</summary>
        private static readonly Dictionary<Player, HashSet<ulong>> bossesShown = new();

        /// <summary>
        /// Setting CreatureLifeRange (WorldServer.json, Docker CREATURE_LIFE_RANGE; default 100 m, the client's own name
        /// fade-out [I live]): how near (3D) a player must be to a creature for its name and health bar
        /// (<see cref="SyncLife"/>). 0 = every player the creature is streamed to. Read at start-up.
        /// </summary>
        public static float LifeRange { get; set; } = 100f;

        /// <summary>The Life value each player's client holds per creature (no entry = no record on that client).</summary>
        private static readonly Dictionary<Player, Dictionary<ulong, uint>> lifeShown = new();

        /// <summary>NPC Class 1 Enter/Release by AttackIndex 0, 1, 2 (see AnimationSelectionVariables).</summary>
        private static readonly (uint Enter, uint Release)[] NpcMeleeSwings =
        {
            (357, 360), (356, 361), (358, 362)
        };
        private static readonly TimeSpan HealInterval = TimeSpan.FromSeconds(4);

        private static readonly TimeSpan SiegeInterval = TimeSpan.FromSeconds(5);
        /// <summary>A siege engine stays "in combat" this long after its last hit or target (no flapping exits / enters).</summary>
        private static readonly TimeSpan SiegeCalm = TimeSpan.FromSeconds(8);

        private static uint Home => TerrainStore.HomeContinent;
    }
}

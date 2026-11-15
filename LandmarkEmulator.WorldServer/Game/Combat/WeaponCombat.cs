namespace LandmarkEmulator.WorldServer.Game.Combat
{
    /// <summary>
    /// Launch weapon combat (wiki "Combat", "Weapons", "Affinity", the weapon pages; the client's own texts): every
    /// weapon has an affinity and two named attacks — Basic (left mouse) and Power (right mouse) — whose descriptions
    /// say what they hit and which affinity property they trigger, e.g. Staff of Frozen Sorrow "Basic Attack: Shatter"
    /// (574445/574446) and "Power Attack: Blizzard" (574447/574448). Each weapon's buttons send its own cast ids (the
    /// client's input chain, <see cref="WeaponInputs"/>: e.g. 1043 / 1045 left, 1044 right for that staff), which name
    /// no attack, so the live server applied the held weapon's attack by button; this class does the same from
    /// <see cref="Kits"/> (<see cref="Kit"/> for the proof of left = Basic, right = Power). A kit may also have a Special attack
    /// (E, input trigger 11): only the four never-live weapons have an E cast in the client's input table (OPEN-LEADS
    /// L163); Desperado's Deadly Arsenal has three named attacks for its three casts (see <see cref="Kit"/>).
    /// <para>
    /// What is the client's: names, descriptions, icons, state effects and impacts. What is ours (the ability data was
    /// server-side and is lost): shapes (reach, arc), damage split, durations and chances — kept as named numbers here
    /// and in <see cref="Statuses.Defs"/>. Charged attacks ("Charge a powerful …") get the charged kind in their caster
    /// info, so the client charges while the button is held and sends FinishChargedCast on release; the server times the
    /// hold (damage 60-100 %, "fully charged" from <see cref="MaxChargeSeconds"/>). Channels ("Channel …") get the
    /// channelled kind: they last while the button is held, a few timed hits at most (the channel section). Frenzy
    /// ("attacks faster") and Supercharge ("cost more energy") change the attacks' cast time and Energy cost in the
    /// caster info the client paces itself by.
    /// </para>
    /// </summary>
    public static partial class WeaponCombat
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        public enum Shape
        {
            /// <summary>Opponents in front within Range, inside ±Size degrees.</summary>
            Cone,
            /// <summary>Everyone within Range of the player.</summary>
            Around,
            /// <summary>The first opponent along the aim, up to Range; Size &gt; 0 also hits those within Size metres of it.</summary>
            FirstHit,
            /// <summary>Every opponent along the aim within Size metres of the line, up to Range.</summary>
            Pierce,
            /// <summary>Everyone within Size metres of the aimed point (at most Range away).</summary>
            AreaAtAim,
            /// <summary>A dash / leap: everyone within Size metres of the path ahead (Range long).</summary>
            Path,
            /// <summary>A blocking stance: nothing is hit now; the next attack from the front is stopped and countered.</summary>
            Block
        }

        /// <summary>
        /// One attack: name / description texts, what it hits, whether "fully charged" applies, channel hits (Ticks, every
        /// TickMs), a per-target rule, a rule once the swing is over, and for blocks the counter's state.
        /// <paramref name="ChargeSeconds"/>: a full charge for this attack (0 = <see cref="MaxChargeSeconds"/>);
        /// <paramref name="Immune"/>: "become immune to incoming attacks" while it runs (Nightfall, Terminal Voltage);
        /// <paramref name="Series"/>: "a series of … attacks, dealing greater damage with each strike" (Rolling Thunder:
        /// each Power Attack in a row deals <see cref="SeriesStep"/> more, the third is the finisher).
        /// <paramref name="DamageRow"/>: the attack hits for the client's AbilityParameterDefinitions row of that id
        /// (<see cref="RowDamage"/>: the same number its description's [*AbilityParamN*] token shows) instead of the
        /// base weapon damage × the kind's multiplier; 0 = the usual damage. <paramref name="Primer"/>: a state on the
        /// player that makes this use the attack's stronger form (<see cref="Swing.Primed"/>; Dirty Fighting), whose hit
        /// is <paramref name="PrimedRow"/> when that is another row (0 = <paramref name="DamageRow"/>).
        /// <paramref name="Channel"/>: a held channel (the attack's text begins "Channel…" / "Chanel…" [P text_695]): the
        /// caster info carries the channelled kind, so the client keeps the cast open while the button is held and sends
        /// CancelCast when it is let go (<see cref="WeaponInputs"/>); the hits (<paramref name="Ticks"/> at most) come
        /// while it is held, and a blocking stance lasts while it is held (see the channel section below).
        /// </summary>
        public sealed record Attack(uint Name, uint Description, Shape Shape, float Range, float Size, bool Charged = false,
            int Ticks = 1, int TickMs = 400, Action<Hit> OnHit = null, Action<Swing> After = null, Status? Counter = null,
            int MaxTargets = 0, uint Effect = 0, float ChargeSeconds = 0f, bool Immune = false, bool Series = false,
            uint DamageRow = 0, Status? Primer = null, uint PrimedRow = 0, bool Channel = false);

        /// <summary>
        /// A weapon's affinity and its attacks: Basic (left mouse and its combo follow-up), Power (right mouse) and, for a
        /// weapon whose input group has an E cast (trigger 11), an optional <paramref name="Special"/>. Without one, an E
        /// cast runs the Power attack (<see cref="AttackFor"/>). <paramref name="PowerFollow"/>: what the right mouse's
        /// follow-up cast (the second press while its follow-up state is open, WeaponInputs step 1, e.g. Overcharged Recon
        /// Blaster 779 → 1077) runs when that is another attack than the first; null = the Power attack again.
        /// <para>
        /// Which button is which is the client's [P]: every weapon entry's DISPLAY_ORDER is 1 for Primary (left) and 2 for
        /// Secondary (right); the seven weapons whose "Basic Attack" text begins "Charge…" are exactly the seven whose
        /// left-click follow-up state stays open longer (1.9-2.45 s, room for a second charge; every other weapon 1.4 s);
        /// the three "Power Attack" texts that speak of using it again (Trick Shot "Dashing again", Shock and Awe
        /// "activate this attack again", Rolling Thunder "a series of leaping attacks") are exactly the three weapons whose
        /// right click has follow-up states (InputActionGroupEntries 423, 419, 443-444). Wiki Weapons: "Primary (default:
        /// Left mouse button), Secondary (default: Right mouse button)"; the weapon pages list Basic then Power.
        /// </para>
        /// </summary>
        public sealed record Kit(Affinity Affinity, Attack Basic, Attack Power, uint Icon, Attack Special = null,
            Attack PowerFollow = null);

        /// <summary>
        /// The attack of a kit that a cast kind runs: Special (E) the kit's own Special when it has one, else its Power
        /// attack; Power the Power attack; the right mouse's follow-up the kit's <see cref="Kit.PowerFollow"/> (else the
        /// Power attack); everything else (left mouse, its follow-up) the Basic attack.
        /// </summary>
        public static Attack AttackFor(Kit kit, WeaponAttacks.Kind kind) => kind switch
        {
            WeaponAttacks.Kind.Special => kit.Special ?? kit.Power,
            WeaponAttacks.Kind.PowerCombo => kit.PowerFollow ?? kit.Power,
            WeaponAttacks.Kind.Power => kit.Power,
            _ => kit.Basic
        };

        /// <summary>One use of an attack.</summary>
        public sealed class Swing
        {
            public Player Player;
            public Kit Kit;
            public Attack Attack;
            public bool Power, Charged;
            public Vector3 Origin, Forward, Aim;
            public uint Damage;
            public readonly List<ulong> Hits = new();
            public readonly HashSet<ulong> Erupted = new();
            /// <summary>Exalt / High Herald's Ring: every weapon property stronger (chances, durations).</summary>
            public float Strength = 1f;
            public bool Ranged;
            /// <summary>The ProjectileDefinitions row drawn for a ranged weapon's shot (0 = none; <see cref="ProjectileRow"/>).</summary>
            public uint Projectile;
            /// <summary>For a Power Attack: how many came before it in a row (0 = first; WeaponAttacks.PowerRunOf).</summary>
            public int Run;
            /// <summary>A channel ran out of Energy: its remaining hits are dropped.</summary>
            public bool Stopped;
            /// <summary>The player had the attack's <see cref="Attack.Primer"/> state when it started (Dirty Fighting).</summary>
            public bool Primed;
        }

        /// <summary>One opponent hit by a swing.</summary>
        public sealed class Hit
        {
            public Swing Swing;
            public ulong Target;
            public uint Dealt;
            public bool Killed;
            public bool Erupted;
            /// <summary>Times this player hit this opponent in a row (same attack kind, within the combo window).</summary>
            public int InARow;
        }

        // ---- Numbers (ours) ------------------------------------------------------------------------------------------

        private const float EruptChance = 0.15f, RegrowthChance = 0.2f, RejuvenateChance = 0.2f, MaeChance = 0.3f;
        private const float BurnPerSecond = 0.15f, RotPerSecond = 0.12f, CondemnPerSecond = 0.1f;
        private const float RevengeShare = 0.3f, ExecuteBelow = 0.2f, SiphonShare = 0.15f;
        private const float FlowEnergy = 10f, IlluminateShare = 0.1f, RegrowthShare = 0.03f, RejuvenateShare = 0.01f;
        private static readonly TimeSpan ComboWindow = TimeSpan.FromSeconds(2);

        /// <summary>
        /// Surge (26 Apr 2016 notes, Supercooled Power set, "Weapon Passive: Surge"): a base damage whatever the energy
        /// spent, only half the stored energy used, more damage per energy but less in total at high energy. Base =
        /// this share of the swing's
        /// damage, plus <see cref="SurgePerEnergy"/> per Energy spent (half the store): at the full 456 that is 342 +
        /// base, below the old all-energy-at-1-each 456; at low reserves it is more. [I] sizes ours.
        /// </summary>
        private const float SurgeBaseShare = 0.3f, SurgePerEnergy = 1.5f;

        /// <summary>Rolling Thunder: each leap in a row deals this much more (×1, ×1.25, ×1.5) [I].</summary>
        private const float SeriesStep = 0.25f;

        /// <summary> 25 May 2016 notes: melee weapons give their wielders a little more passive damage resistance. Our
        /// server had none before, so the melee wielder's resistance is the whole "slightly more": damage taken × 0.9
        /// [I] while a melee weapon (no ranged attack shape, see <see cref="IsMelee"/>) is held.
        /// </summary>
        private const float MeleeResistance = 0.9f;

        /// <summary>
        /// A creature attack counts as a projectile when the attacker is further than this from the player (creature
        /// attacks carry no "ranged" flag here; melee reach is a few metres) [I]. Used by Molten Rebuke (11 May 2016).
        /// </summary>
        private const float ProjectileDistance = 6f;

        /// <summary>
        /// The tooltip keywords of a weapon attack (KeywordDefinitions rows shown to players, HIDE_FROM_CLIENT 0): the kit's
        /// affinity (1 Fire, 2 Water, 3 Shadow, 4 Radiance, 5 Affliction, 6 Earth, 7 Lightning), Ranged 56 / Melee 57, and
        /// Basic Attack 59 for a basic attack [P rows; I: which keywords live put on each attack — server data, L158].
        /// </summary>
        /// <summary>Dev "weaponkeywords on|off": whether weapon attack replies carry their keywords (default on).</summary>
        public static bool SendKeywords { get; set; } = true;

        public static List<uint> KeywordsOf(ItemDefinitionManager.ItemDefinition weapon, uint ability)
        {
            var keywords = new List<uint>();
            Kit kit = KitOf(weapon);
            if (kit == null)
                return keywords;
            uint affinity = kit.Affinity switch
            {
                Affinity.Fire => 1u, Affinity.Water => 2u, Affinity.Shadow => 3u, Affinity.Radiance => 4u,
                Affinity.Affliction => 5u, Affinity.Earth => 6u, Affinity.Lightning => 7u, _ => 0u
            };
            if (affinity != 0)
                keywords.Add(affinity);
            keywords.Add(IsRangedModel(weapon) ? 56u : 57u);
            if (WeaponAttacks.KindOf(ability) is WeaponAttacks.Kind.Basic or WeaponAttacks.Kind.BasicCombo)
                keywords.Add(59u);
            return keywords;
        }

        /// <summary>
        /// Per-weapon rows (Basic, Power) for the 2016 ranged weapons (trace/0695/agent-leads2-d2.md L157) [I: matched by
        /// the rows' bones and the neighbouring effect ids of each weapon's own cast / release effects]: the Supercooled
        /// Power Cannon and the Raygun fire from the shoulder bone R_UpWeaponFlex (Water 115 / 114 Large, Affliction 93 lob /
        /// 99 Large), the Six-Shooters alternate 117 (right) / 118 (left), the Recon Blaster uses the left-hand Lightning
        /// rows (113 / 101), Night Herald's Mercy 119, the Wand of Boundless Light 112 (its release 11574 is the wand's),
        /// the Wanderer's Blazing Bow 111, the Staff of the Lightning Caller 121, the Staff of Frozen Sorrow 97 (Ice),
        /// Lightbringer's Justice 91. Items that share one of these weapons' kit (the pre-launch versions) use its rows.
        /// </summary>
        private static readonly Dictionary<uint, (uint Basic, uint Power)> weaponRows = new()
        {
            [3036] = (115, 114), [3032] = (93, 99), [3040] = (117, 117), [3033] = (113, 101), [4089] = (119, 119),
            [3767] = (112, 112), [3761] = (111, 111), [4107] = (121, 121), [3762] = (97, 97), [3028] = (91, 91)
        };

        /// <summary>Dual revolvers: the shooter's next shot leaves the left hand (row 118) after a right-hand one (117).</summary>
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<Player, bool> leftHandNext = new();

        private static readonly Dictionary<Player, Pace> paces = new();
        private static readonly object sync = new();

        private static readonly Dictionary<Player, Charging> charging = new();

        private static readonly Dictionary<Player, WeaponChannel> channels = new();

        private static readonly List<Area> areas = new();

        private static readonly List<(DateTime At, Action Do)> later = new();

        /// <summary>Runs something after a delay on the server tick (channel hits).</summary>
        private static void Later(int ms, Action action)
        {
            lock (sync)
                later.Add((GameClock.UtcNow.AddMilliseconds(ms), action));
        }

        /// <summary>From <see cref="Statuses.Update"/>: lingering areas and channel hits.</summary>
        public static void Update(DateTime now)
        {
            ExpireCharges(now);
            ExpireChannels(now);
            List<Action> due;
            List<Area> ticking;
            lock (sync)
            {
                due = later.Where(l => l.At <= now).Select(l => l.Do).ToList();
                later.RemoveAll(l => l.At <= now);
                ticking = areas.Where(a => a.Next <= now).ToList();
                foreach (Area a in ticking)
                {
                    a.Next = now.AddSeconds(1);
                    a.TicksLeft--;
                }
                areas.RemoveAll(a => a.TicksLeft < 0);
            }
            foreach (Action a in due)
            {
                try { a(); }
                catch (Exception e) { log.Warn(e, "Delayed weapon hit failed."); }
            }
            foreach (Area a in ticking)
            {
                if (a.Source.Disconnected)
                    continue;
                // Each area on its own, as the delayed hits above: a kill runs story Links (bughunt-combat.md B10).
                try
                {
                    foreach (ulong t in Creatures.InSight(a.Zone, a.At, a.Radius))
                    {
                        if (a.PerTick > 0 && a.TicksLeft >= 0)
                            Creatures.Damage(a.Source, t, a.PerTick, true, impact: false);
                        if (a.Applies is Status st && a.TicksLeft >= 0)
                            Statuses.Apply(t, st, a.Source, power: st == Status.Burn ? a.Damage * BurnPerSecond : 0f);
                        if (a.EndFreeze && a.TicksLeft == 0)
                            Statuses.Apply(t, Status.Freeze, a.Source, seconds: Defs(Status.Freeze) * a.Strength);
                    }
                }
                catch (Exception e)
                {
                    log.Warn(e, "Lingering area tick failed.");
                }
            }
        }

        /// <summary>How long Plate of Unrelenting Vengeance's stronger Siphon lasts after it fires.</summary>
        public static readonly TimeSpan VengeanceSiphon = TimeSpan.FromSeconds(4);

        public static void Forget(Player p)
        {
            lock (sync)
            {
                paces.Remove(p);
                areas.RemoveAll(a => a.Source == p);
                charging.Remove(p);
                channels.Remove(p);
            }
            // The six-shooters' hand (a concurrent map): kept the whole session alive after logout (bughunt-combat.md B9).
            leftHandNext.TryRemove(p, out _);
            ForgetSweeps(p);
            Abilities.Forget(p);
            Statuses.Forget(p);
        }
    }
}

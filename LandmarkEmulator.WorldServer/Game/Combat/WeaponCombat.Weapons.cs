// WeaponCombat.Weapons.cs: part of the partial class WeaponCombat (main file: WeaponCombat.cs).
//
// The weapon kits: every launch weapon's affinity and named attacks with their rules, the generic kit of weapons
// without named attacks, a weapon's affinity, melee or ranged, the projectile row its shots draw (and that row's
// speed), and the keywords of item tooltips.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class WeaponCombat
    {
        // ---- The weapons ---------------------------------------------------------------------------------------------

        private static Dictionary<uint, Kit> kits;

        /// <summary>Weapon item → kit. Pre-launch items (1291 … 1529) share the kit of the launch weapon that replaced them.</summary>
        public static Dictionary<uint, Kit> Kits => kits ??= BuildKits();

        private static Dictionary<uint, Kit> BuildKits()
        {
            var k = new Dictionary<uint, Kit>();
            void Add(Kit kit, params uint[] items) { foreach (uint i in items) k[i] = kit; }

            // Fire — Erupt, Frenzy, Burn.
            Add(new Kit(Affinity.Fire,
                new Attack(574435, 574443, Shape.FirstHit, 35f, 3f,                                   // Explosive Shot
                    After: s => { if (s.Erupted.Count > 0) Grant(s, Status.Frenzy); }),
                new Attack(574436, 574444, Shape.Cone, 15f, 35f,                                      // Immolating Barrage
                    OnHit: h => { if (h.Erupted) Burn(h); }), 12211), 3761, 1296);
            Add(new Kit(Affinity.Fire,
                new Attack(576300, 576301, Shape.Cone, 5f, 60f,                                       // Fiery Cleave
                    OnHit: h => { if (Statuses.Has(h.Target, Status.Burn)) Grant(h.Swing, Status.Frenzy); }),
                new Attack(576303, 576302, Shape.Cone, 6f, 50f, Charged: true,                        // Conflagration
                    After: s => { if (s.Charged) Field(s, s.Origin + s.Forward * 4f, 4f, 4, Status.Burn, 0f, effect: 11613); }), 12211), 3031);
            Add(new Kit(Affinity.Fire,
                new Attack(573122, 573124, Shape.Cone, 5f, 60f,                                       // Cinder Strike
                    OnHit: h => { if (Statuses.Has(h.Target, Status.Burn)) Grant(h.Swing, Status.Frenzy); }),
                new Attack(573125, 573126, Shape.Block, 4f, 60f, Counter: Status.Burn, Channel: true), 12211), 3030); // Molten Rebuke

            // Water — Flow, Surge, Freeze.
            Add(new Kit(Affinity.Water,
                new Attack(574445, 574446, Shape.FirstHit, 35f, 3f, Charged: true,                    // Shatter
                    OnHit: h => { if (h.Swing.Charged) Surge(h); }),
                new Attack(574447, 574448, Shape.AreaAtAim, 30f, 5f,                                  // Blizzard
                    After: s => Field(s, s.Aim, 5f, 4, null, 0.25f, endFreeze: true, effect: 11528)), 12207), 3762, 1291);
            // Supercooled Power Cannon. 26 Apr 2016 (Tidal Burst): hitting a frozen target triggers surge, and the
            // minimum and maximum charge times are longer (1.5 s full charge [I]); the client text 574718 adds "When
            // fully
            // charged this attack passes through multiple opponents, granting Flow for each opponent hit". Torrent:
            // freezes faster (2 hits in a row instead of 3 [I]), its projectiles pass through several opponents (the
            // cone hits everyone in front), and it no longer triggers surge.
            Add(new Kit(Affinity.Water,
                new Attack(574717, 574718, Shape.FirstHit, 35f, 0f, Charged: true, ChargeSeconds: 1.5f, // Tidal Burst
                    OnHit: TidalBurstHit,
                    After: s =>
                    {
                        if (!s.Charged)
                            return;
                        foreach (ulong t in Pierce(s, 35f, 1.5f).Where(t => !s.Hits.Contains(t)))
                            Strike(s, t, s.Damage, then: TidalBurstHit);
                    }),
                new Attack(574719, 574720, Shape.Cone, 15f, 25f, Ticks: 4, TickMs: 300, Channel: true, // Torrent
                    OnHit: h => { if (h.InARow >= 2) Apply(h, Status.Freeze); }), 12207), 3036);
            Add(new Kit(Affinity.Water,
                new Attack(576334, 576335, Shape.Cone, 6f, 45f,                                       // Fracture
                    OnHit: h => { if (Statuses.Has(h.Target, Status.Freeze)) Surge(h); }),
                new Attack(576336, 576337, Shape.Around, 6f, 0f, Charged: true, Effect: 11533,        // Frozen Domain
                    OnHit: h => { if (h.Swing.Charged) Apply(h, Status.Freeze); }), 12207), 4097, 3029);

            // Lightning — Supercharge, Energize, Electrocute.
            Add(new Kit(Affinity.Lightning,
                new Attack(574449, 574450, Shape.Cone, 5f, 80f,                                       // Arcing Strike
                    After: s =>
                    {
                        if (s.Hits.Count > 0 && SecondInARow(s))
                        {
                            Chain(s, 5f, 0.5f);
                            Grant(s, Status.Supercharge);
                        }
                    }),
                // Terminal Voltage: client text 574555 (the wiki's tooltip for this attack): "Transform into pure energy
                // and become immune to incoming attacks as you leap towards opponents in front of you, dealing damage in
                // a small area on impact. If you are Supercharged all opponents are also Electrocuted." — a leap, not a
                // charged attack (it was a charged cone that Electrocuted when fully charged).
                new Attack(574451, 574555, Shape.Path, 8f, 3f, Immune: true,                          // Terminal Voltage
                    OnHit: h => { if (Statuses.Has(h.Swing.Player.PlayerGuid, Status.Supercharge)) Apply(h, Status.Electrocute); }),
                12209), 3763, 1503);
            Add(new Kit(Affinity.Lightning,
                new Attack(574721, 574722, Shape.FirstHit, 35f, 0f, Charged: true,                    // Feedback
                    OnHit: h => { if (h.Swing.Charged) Apply(h, Status.Electrocute); }),
                // Shock and Awe: 25 May 2016, the first shot reaches as far as the later ones, but its area is
                // narrower: 15 m (the volley's reach) and ±30° instead of 10 m / ±50° [I].
                new Attack(574723, 574724, Shape.Cone, 15f, 30f,                                      // Shock and Awe
                    OnHit: h => { if (Statuses.Has(h.Target, Status.Electrocute)) Grant(h.Swing, Status.Supercharge); }), 12209,
                // "For a short time after leaping you can activate this attack again to channel a rapid volley of shots at
                // your opponents" (574724): the right mouse's follow-up 1077 (InputActionGroupEntries 419, state 128 open
                // from 0.45 s for 1.85 s after 779) [P]. A held channel; 25 May 2016 "Decreased energy cost over time"
                // (P5582) is its per-shot cost (WeaponAttacks.Balance). Reach / arc / five shots 0.2 s apart are ours [I];
                // the volley keeps Shock and Awe's Supercharge rule.
                PowerFollow: new Attack(574723, 574724, Shape.Cone, 15f, 20f, Ticks: 5, TickMs: 200, Channel: true,  // the volley
                    OnHit: h => { if (Statuses.Has(h.Target, Status.Electrocute)) Grant(h.Swing, Status.Supercharge); })), 3033);
            Add(new Kit(Affinity.Lightning,
                new Attack(576330, 576331, Shape.FirstHit, 35f, 0f, Charged: true,                    // Crackling Orb
                    OnHit: h => { if (h.Swing.Charged) Grant(h.Swing, Status.Supercharge); }),
                new Attack(576332, 576333, Shape.AreaAtAim, 25f, 5f, Effect: 12784,                   // Static Bomb
                    OnHit: h => { if (Statuses.Has(h.Swing.Player.PlayerGuid, Status.Supercharge)) Apply(h, Status.Electrocute); }), 12209), 4107);
            Add(new Kit(Affinity.Lightning,
                new Attack(576428, 576436, Shape.Cone, 5f, 60f, Charged: true,                        // Overcharge
                    OnHit: h => { if (h.Swing.Charged) Grant(h.Swing, Status.Supercharge); }),
                // Rolling Thunder (25 May 2016 notes = client text 576437): "Execute a series of leaping attacks,
                // dealing greater damage to all opponents in front of you with each strike. The third attack in a row
                // also briefly makes you immune to incoming attacks and Electrocutes all opponents hit." (It used the
                // Supercharged rule of Terminal Voltage before.)
                new Attack(576424, 576437, Shape.Path, 10f, 3f, Effect: 12782, Series: true,          // Rolling Thunder
                    OnHit: h => { if (h.Swing.Run % 3 == 2) Apply(h, Status.Electrocute); }), 12209), 3027);

            // Earth — Harden, Regrowth, Crush.
            Add(new Kit(Affinity.Earth,
                new Attack(574452, 574453, Shape.Cone, 5f, 60f,                                       // Assault
                    OnHit: h => { if (Statuses.Has(h.Target, Status.Crush)) Grant(h.Swing, Status.Harden); }),
                new Attack(574454, 574455, Shape.Path, 8f, 3f, Charged: true,                         // Overrun
                    OnHit: h => { if (h.Swing.Charged && h.Swing.Hits.Count == 1) Apply(h, Status.Crush); }), 12213), 3764, 1293);
            Add(new Kit(Affinity.Earth,
                new Attack(574876, 574877, Shape.Cone, 20f, 20f, Ticks: 3, TickMs: 250, Channel: true, // Unload
                    OnHit: h => Apply(h, Status.Exposed)),
                // Trick Shot, 26 Apr 2016: its projectiles pass through several opponents — no 3-target cap any more;
                // it crushes opponents Unload hit recently, and a second use after a hit grants Harden (kept below).
                new Attack(574878, 574879, Shape.Around, 12f, 0f,                                     // Trick Shot
                    OnHit: h => { if (Statuses.Has(h.Target, Status.Exposed)) { Statuses.Remove(h.Target, Status.Exposed); Apply(h, Status.Crush); } },
                    After: s =>
                    {
                        if (s.Hits.Count > 0 && Recently(s.Player, "trickshot", TimeSpan.FromSeconds(4)))
                            Grant(s, Status.Harden);
                        if (s.Hits.Count > 0) Mark(s.Player, "trickshot");
                    }), 12213), 3040);
            Add(new Kit(Affinity.Earth,
                new Attack(573199, 573202, Shape.Cone, 5f, 50f,                                       // Decimate
                    OnHit: h => { if (h.InARow >= 2) Apply(h, Status.Crush); }),
                new Attack(573200, 573203, Shape.Around, 5f, 0f, Effect: 12732,                       // Obliteration Turn
                    After: s => { if (s.Hits.Any(t => Statuses.Has(t, Status.Crush))) Grant(s, Status.Harden); }), 12213), 3035);

            // Affliction — Infect, Rot, Cripple.
            Add(new Kit(Affinity.Affliction,
                new Attack(574456, 574457, Shape.Around, 4f, 0f,                                      // Debilitating Shiv
                    After: s =>
                    {
                        if (s.Hits.Count > 0 && SecondInARow(s))
                            foreach (ulong t in Chain(s, 6f, 0.5f))
                                Statuses.Apply(t, Status.Cripple, s.Player, seconds: Defs(Status.Cripple) * s.Strength);
                    }),
                // Contaminate, 25 May 2016: a larger area — 4.5 m round the impact, was 3 m [I].
                new Attack(574458, 574459, Shape.FirstHit, 12f, 4.5f,                                 // Contaminate
                    OnHit: h => Rot(h)), 12205), 3765, 1517);
            Add(new Kit(Affinity.Affliction,
                new Attack(576304, 576305, Shape.Cone, 5f, 60f,                                       // Enfeeble
                    OnHit: h => { if (Statuses.Has(h.Target, Status.Rot)) Apply(h, Status.Cripple); }),
                new Attack(576306, 576307, Shape.Block, 4f, 60f, Counter: Status.Rot, Channel: true), 12205), 4091); // Corrupting Revenge
            // Diabolical Scientist's Raygun. The two attacks' rules were swapped: the wiki page gives "Ooze Bolt: Lob a
            // bolt of contaminated ooze … explodes on impact dealing damage and inflicting Rot on all opponents in the
            // area" (client text 573035) and "Sludge Storm: Charge a powerful attack … When fully charged this attack
            // passes through multiple opponents, dealing damage and inflicting Cripple on each one" (573071, 76 Energy),
            // and the 25 May 2016 notes agree: the basic shots fly flatter and hit a larger area (4 m [I]); the power
            // attack lets you move a little faster while charging but roots you briefly after the shot (movement is the
            // client's).
            Add(new Kit(Affinity.Affliction,
                new Attack(573028, 573035, Shape.AreaAtAim, 30f, 4f, OnHit: h => Rot(h), Effect: 11638),  // Ooze Bolt
                new Attack(573069, 573071, Shape.FirstHit, 35f, 0f, Charged: true,                    // Sludge Storm
                    After: s =>
                    {
                        if (!s.Charged)
                            return;
                        foreach (ulong t in Pierce(s, 35f, 1.5f).Where(t => !s.Hits.Contains(t)))
                            Strike(s, t, s.Damage, then: h => Apply(h, Status.Cripple));
                        foreach (ulong t in s.Hits.ToList())
                            Statuses.Apply(t, Status.Cripple, s.Player, seconds: Defs(Status.Cripple) * s.Strength);
                    }), 12205), 3032);

            // Shadow — Siphon, Torment, Condemn.
            Add(new Kit(Affinity.Shadow,
                new Attack(574460, 574461, Shape.Cone, 6f, 50f, Charged: true,                        // Shadow Rend
                    OnHit: h => { if (h.Swing.Charged) Condemn(h); }),
                new Attack(574462, 574463, Shape.Cone, 6f, 50f, Ticks: 4, TickMs: 400, Channel: true, // Dark Embrace
                    OnHit: h => { if (Statuses.Has(h.Target, Status.Condemn)) Apply(h, Status.Torment); }), 12217), 3766, 1528);
            Add(new Kit(Affinity.Shadow,
                new Attack(574880, 574882, Shape.Path, 8f, 3f,                                        // Hateseeker
                    OnHit: h => { if (Statuses.Has(h.Target, Status.Torment)) Condemn(h); }),
                new Attack(574881, 574883, Shape.Cone, 6f, 60f, Immune: true,                         // Nightfall
                    OnHit: h => Apply(h, Status.Torment)), 12217), 3039, 3034);
            Add(new Kit(Affinity.Shadow,
                new Attack(576223, 576224, Shape.FirstHit, 40f, 0f,                                   // Cursed Bolt
                    OnHit: h => { if (h.InARow >= 3) Condemn(h); }),
                new Attack(576220, 576222, Shape.Cone, 20f, 30f, Charged: true, Effect: 12737,        // Agonizing Volley
                    OnHit: h => { if (h.Swing.Charged) Apply(h, Status.Torment); }), 12217), 4089);

            // Radiance — Illuminate, Exalt, Rejuvenate.
            Add(new Kit(Affinity.Radiance,
                new Attack(574464, 574465, Shape.FirstHit, 25f, 0f,                                   // Brilliance
                    After: s =>
                    {
                        if (s.Hits.Count > 0 && SecondInARow(s))
                        {
                            Chain(s, 6f, 1f);
                            Grant(s, Status.Illuminate);
                        }
                    }),
                // Cascade: Exalt round the first opponent hit. A hit that killed leaves no position (PositionOfGuid is
                // null for the dead), so a Cascade that killed everything it hit falls back to the aimed point (AimPoint:
                // the first creature on the ray). Before, .First() threw there, the exception left Abilities.HandleCast
                // before the cast's answer, and the client stayed "casting" (bughunt-combat.md B1).
                new Attack(574466, 574467, Shape.Pierce, 20f, 2.5f,                                   // Cascade
                    After: s =>
                    {
                        if (s.Hits.Count > 0)
                            ExaltAllies(s, s.Hits.Select(Creatures.PositionOfGuid).OfType<Vector3>().DefaultIfEmpty(s.Aim).First(), 10f);
                    }), 12215), 3767, 1529);
            Add(new Kit(Affinity.Radiance,
                new Attack(574884, 574885, Shape.Cone, 5f, 60f, Charged: true,                        // Smite
                    After: s => { if (s.Charged && s.Hits.Count > 0) Grant(s, Status.Exalt); }),
                new Attack(574886, 574887, Shape.Around, 6f, 0f, Ticks: 5, TickMs: 400, Effect: 10300, Channel: true, // Consecrate
                    After: s => Consecrate(s)), 12215), 3037);
            Add(new Kit(Affinity.Radiance,
                new Attack(576314, 576315, Shape.Cone, 5f, 60f,                                       // Sanctify
                    After: s => { if (s.Hits.Count > 0 && Statuses.Has(s.Player.PlayerGuid, Status.Exalt)) Grant(s, Status.Illuminate); }),
                new Attack(576316, 576317, Shape.Cone, 6f, 50f, Charged: true,                        // Righteous Swing
                    After: s =>
                    {
                        if (!s.Charged)
                            return;
                        var orb = Pierce(s, 20f, 2f).Where(t => !s.Hits.Contains(t)).ToList();
                        foreach (ulong t in orb)
                            Strike(s, t, s.Damage);
                        if (orb.Count > 0 || s.Hits.Count > 0)
                            ExaltAllies(s, s.Player.Position, 10f);
                    }), 12215), 4096);

            // Desperado's Deadly Arsenal (OPEN-LEADS L163; spec B4 in trace/0695/agent-leads4.md): a revolver and a shank
            // (model Wield_Gun1H_Gunslinger_…, secondary Wield_Shank_Bottle_…), Affliction (description 574440). Its input
            // group 78 has three casts, LMB 793 / RMB 794 / E 795 (InputActionGroupEntries 345-347) [P], and the client has
            // three named attacks for it whose texts match a revolver shot, a shank stab and a dive: 573167 Run n' Gun /
            // 573170, 573168 Get 'em Good / 573171, 573169 All or Nothin' / 573172 [P text]; name ↔ button by text order =
            // cast order, with the damage rows rising the same way [I strong]. It never reached players: its recipe 3999
            // is one of the four retired weapon recipes (RecipeBook.RetiredRecipeItems), the four weapons with an E cast;
            // only an admin-granted copy uses this kit. Damage is each row the description names ([*AbilityParamN*],
            // RowDamage) [P formula; I that live hit for the row]. Dirty Fighting 573184: "a 25 % chance to gain Dirty
            // Fighting for the next 4 seconds" whenever a shot lands; the next attack uses its Dirty Fighting form and
            // spends it (Use). Ranges / arcs and the dive's timing are ours [I].
            Add(new Kit(Affinity.Affliction,
                // Run n' Gun: a revolver shot (row 703); Dirty Fighting: "Aim for a weak spot", row 706 and a 2 s Snare.
                new Attack(573167, 573170, Shape.FirstHit, 35f, 0f, DamageRow: 703, Primer: Status.DirtyFighting, PrimedRow: 706,
                    OnHit: h => { if (h.Swing.Primed) Apply(h, Status.Snare); },
                    After: s =>
                    {
                        if (s.Hits.Count > 0 && GameRandom.Shared.NextDouble() < DirtyFightingChance)
                            Statuses.Apply(s.Player.PlayerGuid, Status.DirtyFighting, s.Player);
                    }),
                // Get 'em Good: a shank stab at the opponents in front (row 704); Dirty Fighting: "Leave an ugly wound",
                // row 707 three times over the next 3 s.
                new Attack(573168, 573171, Shape.Cone, 5f, 60f, DamageRow: 704, Primer: Status.DirtyFighting,
                    OnHit: h => { if (h.Swing.Primed) Bleed(h.Swing, h.Target, 707); }),
                12205,
                // All or Nothin' (E): a dive forward firing mid-air shots at the opponents in front (row 710; Dirty
                // Fighting: row 711 and a 2 s Snare), then on landing a shank hit on everyone in front (row 708; Dirty
                // Fighting: an additional row 709 three times over 3 s; DesperadoShank).
                Special: new Attack(573169, 573172, Shape.Cone, 15f, 35f, DamageRow: 710, Primer: Status.DirtyFighting,
                    PrimedRow: 711,
                    OnHit: h => { if (h.Swing.Primed) Apply(h, Status.Snare); },
                    After: s => Later(DiveLandingMs, () => DesperadoShank(s)))), 3038);
            log.Info($"Weapon kits: {k.Count} weapons.");
            return k;
        }

        /// <summary>
        /// Weapons with no named attacks in the client (Lightbringer's Justice …): the generic
        /// "Basic Attack" / "Power Attack" names, a shot or a swing by the weapon's model, and the affinity's main
        /// opponent state on Power hits.
        /// </summary>
        private static Kit GenericKit(ItemDefinitionManager.ItemDefinition weapon)
        {
            Affinity a = AffinityOf(weapon);
            bool ranged = IsRangedModel(weapon);
            Status? main = a switch
            {
                Affinity.Fire => Status.Burn, Affinity.Water => Status.Freeze, Affinity.Lightning => Status.Electrocute,
                Affinity.Earth => Status.Crush, Affinity.Affliction => Status.Rot, Affinity.Shadow => Status.Torment, _ => null
            };
            var basic = ranged ? new Attack(565568, 0, Shape.FirstHit, 35f, 0f) : new Attack(565568, 0, Shape.Cone, 5f, 60f);
            var power = new Attack(565569, 0, Shape.Cone, ranged ? 15f : 6f, 45f,
                OnHit: h => { if (main is Status m) Apply(h, m); },
                After: s => { if (a == Affinity.Radiance && s.Hits.Count > 0) Grant(s, Status.Exalt); });
            return new Kit(a, basic, power, AttackIcon(a));
        }

        public static uint AttackIcon(Affinity a) => a switch
        {
            Affinity.Affliction => 12205, Affinity.Water => 12207, Affinity.Lightning => 12209, Affinity.Fire => 12211,
            Affinity.Earth => 12213, Affinity.Radiance => 12215, Affinity.Shadow => 12217, _ => 9898
        };

        /// <summary>The weapon's affinity: its description is the affinity text (574424 Fire, 574437 Water … 574442 Radiance).</summary>
        public static Affinity AffinityOf(ItemDefinitionManager.ItemDefinition weapon)
        {
            if (weapon == null)
                return Affinity.None;
            if (Kits.TryGetValue(weapon.Id, out Kit kit))
                return kit.Affinity;
            return weapon.DescriptionId switch
            {
                574424 => Affinity.Fire, 574437 => Affinity.Water, 574438 => Affinity.Lightning, 574439 => Affinity.Earth,
                574440 => Affinity.Affliction, 574441 => Affinity.Shadow, 574442 => Affinity.Radiance, _ => Affinity.None
            };
        }

        public static Kit KitOf(ItemDefinitionManager.ItemDefinition weapon)
            => weapon == null ? null : Kits.TryGetValue(weapon.Id, out Kit k) ? k : GenericKit(weapon);

        /// <summary>Tidal Burst on one opponent: Surge if it was Frozen; a fully charged shot grants Flow per opponent hit.</summary>
        private static void TidalBurstHit(Hit h)
        {
            if (Statuses.Has(h.Target, Status.Freeze)) Surge(h);
            if (h.Swing.Charged) Grant(h.Swing, Status.Flow);
        }

        /// <summary>
        /// Is the weapon a melee weapon (25 May 2016 passive damage resistance)? Not a ranged model (bow, gun, raygun,
        /// cannon, staff, wand). This split matches the wiki's "Melee weapons" / "Ranged weapons" categories for all 31
        /// kit weapons (e.g. the daggers are melee although Contaminate leaps 12 m).
        /// </summary>
        public static bool IsMelee(ItemDefinitionManager.ItemDefinition weapon) => weapon != null && !IsRangedModel(weapon);

        /// <summary>
        /// The flying shot a ranged weapon draws (Projectiles 0xEE; OPEN-LEADS L157): bows an arrow, the other ranged weapons
        /// (staffs, wands, guns, rayguns) a bolt, in the kit's affinity. Rows by their trail effects [P: the
        /// ActorCompositeEffectDefinitions names]: arrows 85 Physical, 86 Affliction, 87 Fire, 88 Lightning, 89 Shadow, 90 Ice,
        /// 91 Radiance, 92 Water (80 m/s); bolts 94 Fire, 95 Radiance, 96 Lightning, 98 Shadow, 100 Affliction, 109 Physical
        /// (40 m/s), 108 Water (80 m/s). Which row live used per weapon was server data [I: by affinity; Earth = Physical,
        /// Water = the Water trail].
        /// </summary>
        public static uint ProjectileRow(ItemDefinitionManager.ItemDefinition weapon, Affinity affinity, bool power = false)
        {
            if (weapon == null || !IsRangedModel(weapon))
                return 0;
            if (WeaponRows(weapon) is (uint basic, uint strong))
                return power ? strong : basic;
            bool bow = (weapon.ModelFile ?? "").Contains("_Bow_");
            return affinity switch
            {
                Affinity.Affliction => bow ? 86u : 100u,
                Affinity.Fire => bow ? 87u : 94u,
                Affinity.Lightning => bow ? 88u : 96u,
                Affinity.Shadow => bow ? 89u : 98u,
                Affinity.Radiance => bow ? 91u : 95u,
                Affinity.Water => bow ? 92u : 108u,
                _ => bow ? 85u : 109u
            };
        }

        private static (uint Basic, uint Power)? WeaponRows(ItemDefinitionManager.ItemDefinition weapon)
        {
            if (weaponRows.TryGetValue(weapon.Id, out var rows))
                return rows;
            if (Kits.TryGetValue(weapon.Id, out Kit kit))
                foreach (var (id, known) in weaponRows)
                    if (Kits.TryGetValue(id, out Kit other) && ReferenceEquals(other, kit))
                        return known;
            return null;
        }

        private static Dictionary<uint, float> rowSpeeds;

        /// <summary>
        /// A row of the client's ProjectileDefinitions.txt as the server reads it (step S10 of the rework: the typed
        /// client-table reader, columns by header name, invariant numbers). Lenient and nullable: an id or a speed that
        /// does not read, is empty or is missing (a short row) is null, and such a row is skipped, as the positional reader
        /// before it skipped one.
        /// </summary>
        [ClientTable("ProjectileDefinitions.txt", Lenient = true)]
        private sealed class ProjectileDefinitionRow
        {
            public uint? Id { get; set; }
            public float? Speed { get; set; }
        }

        /// <summary>A ProjectileDefinitions row's SPEED (m/s), read from the client's table [P]; 40 when unknown.</summary>
        private static float ProjectileSpeed(uint row)
        {
            if (rowSpeeds == null)
            {
                var speeds = new Dictionary<uint, float>();
                foreach (ProjectileDefinitionRow r in GameDataTables.Rows<ProjectileDefinitionRow>())
                    if (r.Id is uint id && r.Speed is float speed)
                        speeds[id] = speed;
                rowSpeeds = speeds;
            }
            return rowSpeeds.TryGetValue(row, out float v) && v > 0f ? v : 40f;
        }

        /// <summary>
        /// The keywords an item's tooltip lists (InventoryPacketItemTooltipReply 0x2D / 0x12, the record's 4th int list:
        /// FUN_142c34c30 reads u32 n, n × u32 into the list ItemTooltipInfo FUN_143763a20 walks; trace/0695/agent-leads2-d2.md
        /// L158) [P]: a weapon's affinity and Ranged 56 / Melee 57, a chest armour's or an accessory's affinity, a pet
        /// figurine Pet 86. This reply is the only source of an item tooltip's keywords: the item definition carries none
        /// (items.json has no keyword field; definition +0xd0 is a plain u32, FUN_142c176d0), and FUN_143763a20's only other
        /// caller is the weapon variant FUN_14376ec10 with the same record [P]. Armour and accessories: the wiki's Armor /
        /// Accessories pages call their affinity associations "keywords" and Affinity (Equipment List) lists each piece's
        /// affinity (as Gear.cs) [P source; I that the tooltip showed exactly the affinity keyword].
        /// </summary>
        /// <summary>The KeywordDefinitions row of an affinity (1 Fire … 7 Lightning, the rows with icons) [P rows].</summary>
        public static uint KeywordOf(Affinity a) => a switch
        {
            Affinity.Fire => 1u, Affinity.Water => 2u, Affinity.Shadow => 3u, Affinity.Radiance => 4u,
            Affinity.Affliction => 5u, Affinity.Earth => 6u, Affinity.Lightning => 7u, _ => 0u
        };

        public static List<uint> ItemKeywordsOf(ItemDefinitionManager.ItemDefinition item)
        {
            var keywords = new List<uint>();
            if (item == null)
                return keywords;
            if (Pets.IsFigurine(item.Id))
                keywords.Add(86u);
            else if (Kits.ContainsKey(item.Id) || (item.EquipSlotId == 2 && AffinityOf(item) != Affinity.None))
            {
                Kit kit = KitOf(item);
                uint affinity = kit?.Affinity switch
                {
                    Affinity.Fire => 1u, Affinity.Water => 2u, Affinity.Shadow => 3u, Affinity.Radiance => 4u,
                    Affinity.Affliction => 5u, Affinity.Earth => 6u, Affinity.Lightning => 7u, _ => 0u
                };
                if (affinity != 0)
                    keywords.Add(affinity);
                keywords.Add(IsRangedModel(item) ? 56u : 57u);
            }
            else if (Gear.ArmourAffinity(item.Id) is var armour and not Affinity.None)
                keywords.Add(KeywordOf(armour));
            else if (Gear.AccessoryAffinity(item.Id) is var accessory and not Affinity.None)
                keywords.Add(KeywordOf(accessory));
            return keywords;
        }

        private static bool IsRangedModel(ItemDefinitionManager.ItemDefinition w)
        {
            string m = w?.ModelFile ?? "";
            return m.Contains("_Bow_") || m.Contains("_Gun") || m.Contains("Shrinkray") || m.Contains("_Staff_")
                || m.Contains("_Wand_") || m.Contains("Pulverizer");
        }
    }
}

// Abilities.Casts.cs: part of the partial class Abilities (main file: Abilities.cs).
//
// The cast entry point: the client's AbilityCastAttempt (HandleCast) with its cast key check, the aimed-at entity of a
// cast, and the gear checks the cast routing uses (combat gear, consumables, combat range).

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class Abilities
    {
        /// <summary>
        /// The cast hash the 0.695 client puts in a CastAttempt (0x27 / 1, +0x20) for its cast counter (+0x28): FUN_142e0f810
        /// ("send cast to zone") takes the counter at player +0x753f4 (then increments it) and computes
        /// ((counter &amp; 0xff) ^ CastKeySeed) * 0x502c3f11, the seed being SendSelf +0x753f0 [P]. The pair {caster guid,
        /// cast hash} is the cast's identity: every answer (CastSuccess, CastFail, AbilityEnd, the targeter messages)
        /// echoes it, and the client matches its pending cast by it. Seed handling: <see cref="Player.CastKeySeed"/>
        /// (OPEN-LEADS L189).
        /// </summary>
        public static uint CastKey(uint seed, uint counter) => unchecked(((counter & 0xff) ^ seed) * 0x502c3f11u);

        /// <summary>
        /// Whether a cast's hash is the one this session's client computes. A mismatch is only logged: the answers echo the
        /// client's own hash either way, so the cast still works (live's handling of a wrong key is not recorded).
        /// </summary>
        public static bool CastKeyMatches(uint seed, uint counter, uint hash) => CastKey(seed, counter) == hash;

        /// <summary>
        /// A cast from the client. Item abilities are allowed when the player has an item that gives them: tools
        /// must be held, usable items (potions, gadgets, dynamite, campfire) go to Consumables.
        /// </summary>
        public static void HandleCast(Player session, AbilityCastAttempt attempt)
        {
            if (!CastKeyMatches(session.CastKeySeed, attempt.Sequence, attempt.CastHash))
                log.Debug($"{session.CharacterName}: cast {attempt.AbilityId} hash 0x{attempt.CastHash:X8} is not this session's key for "
                    + $"counter {attempt.Sequence} (0x{CastKey(session.CastKeySeed, attempt.Sequence):X8}); answered as usual.");
            // Any cast shows the client is not stuck in a channel it let go of (MovementEffects.Release).
            MovementEffects.NoteCast(session);
            log.Debug($"Cast {attempt.AbilityId} by {session.CharacterName} at <{attempt.TargetX:F2}, {attempt.TargetY:F2}, "
                + $"{attempt.TargetZ:F2}> ring {attempt.RingPoint?.ToString("F2") ?? "none"} tail {BitConverter.ToString(attempt.Tail ?? Array.Empty<byte>())}");
            if (TravelAbilities.Contains(attempt.AbilityId))
            {
                Travel(session, attempt);
                return;
            }
            if (attempt.AbilityId == Health.ReviveInteractionAbility)
            {
                Answer(session, attempt);
                Health.ReviveBy(session, PlayerManager.FindByGuid(TargetGuid(attempt, session)) ?? FindPlayerIn(attempt.Tail, session));
                return;
            }
            CharacterItemModel source = session.Inventory.Items.FirstOrDefault(i =>
                ItemDefinitionManager.Get(i.ItemDefinitionId)?.Abilities.Any(a => a.AbilityId == attempt.AbilityId) == true
                && (i.Container == Inventory.Inventory.EquippedContainer || IsConsumable(i)));
            if (source == null)
            {
                // Weapon combo abilities aren't listed on items: with a weapon held, the cast is a melee swing.
                // Shift's Heroic Movement (326) is cast with a weapon in hand too: it is not an attack.
                if (HoldsWeapon(session) && attempt.AbilityId != HeroicMovementAbility && !BootAbilities.IsBootAbility(attempt.AbilityId))
                {
                    // Which ids are the basic / power attack isn't decoded yet (the weapon set picks them); logged so a
                    // real fight shows them (goals 1273 basic attack, 1274 power attack).
                    // Ranged weapons aim with the reticle: the cast's point is the player's own position and the creature
                    // under the reticle comes in the tail (or as the player's target), so strike that first.
                    ulong target = TargetGuid(attempt, session);
                    var ray = attempt.AimRay(session.Position);
                    if (Grief.EquipmentLocked(session))
                    {
                        // Grief equipment lock: the client itself fires no weapon then (Grief.EquipmentLocked).
                        log.Info($"{session.CharacterName} weapon cast {attempt.AbilityId}: refused, grief level {Grief.LevelOf(session)}.");
                        Refuse(session, attempt);
                        return;
                    }
                    if (!WeaponAttacks.PayEnergy(session, attempt.AbilityId))
                    {
                        log.Debug($"{session.CharacterName} weapon cast {attempt.AbilityId}: not enough energy.");
                        Refuse(session, attempt);
                        return;
                    }
                    uint damage = AttackDamage(session, attempt.AbilityId);
                    AttackGoal(session, attempt.AbilityId);
                    var facing = ray is var (o, d) ? o + d * 10f : new System.Numerics.Vector3(attempt.TargetX, attempt.TargetY, attempt.TargetZ);
                    int stage = WeaponAttacks.NextStage(session, attempt.AbilityId);
                    WeaponAttacks.Animation? swing = WeaponAttacks.AttackAnimation(HeldWeapon(session), attempt.AbilityId, stage);
                    var aimPoint = new System.Numerics.Vector3(attempt.TargetX, attempt.TargetY, attempt.TargetZ);
                    // A charged attack ("Charge a powerful …"): the client charges until the button is let go, then
                    // sends FinishChargedCast; the attack and the cast's answer wait for that (an answer now would end
                    // the charge: CastSuccess clears the client's charging state, FUN_142d7a370). The others see the
                    // wind-up now and the strike at the let-go (WeaponCombat.BeginCharge / FinishCharge), as the
                    // caster's own client gets its strike only with the answer. Until 2026-10-18 the uncharged pair below
                    // went out first as well, so the others saw the strike ReleaseMs after the press while the caster was
                    // still charging, then a second strike at the let-go.
                    bool charged = Combat.WeaponCombat.BeginCharge(session, attempt, HeldWeapon(session), damage, swing, facing);
                    PressLook look = LookAtPress(charged, swing);
                    if (look == PressLook.Pair && swing is { } a)
                        Emotes.ShowWeaponAttack(session, a.Enter, a.Release, a.ReleaseMs, facing);
                    else if (look == PressLook.Gun)
                        Emotes.ShowAttack(session, facing);
                    if (charged)
                        return;
                    // Site games and encounters (players as targets) first; then the held weapon's own attack
                    // (Combat.WeaponCombat: its shape, affinity properties and armour effects); a creature under the
                    // reticle that the attack's shape missed still takes a plain hit - unless the swing waits for the
                    // client's Sweep targeter (WeaponCombat.Targeters, L170), which is then the one authority for its hits.
                    Combat.WeaponCombat.CheckWeapon(session);
                    // A blocking stance (Molten Rebuke, Corrupting Revenge) hits nothing when raised: only Use runs for it
                    // (it puts the Block state on), and its false is no miss, so neither a duel / site-game opponent nor
                    // the targeted creature takes a plain hit (before, raising the block with a creature targeted dealt it a
                    // Power Attack's damage from up to 30 m; bughunt-combat.md B2). A dead player's cast hits nothing.
                    bool noHit = Combat.WeaponCombat.IsBlock(HeldWeapon(session), attempt.AbilityId) || Health.IsDead(session);
                    bool hit = false;
                    try
                    {
                        hit = (!noHit && InstancedGames.Hit(session, target, ray, aimPoint, damage, CombatRange))
                            || (!noHit && Encounters.Hit(session, target, ray, aimPoint, damage, CombatRange))
                            || Combat.WeaponCombat.Use(session, attempt, HeldWeapon(session), attempt.AbilityId, damage)
                            || (!noHit && target != 0 && target != session.PlayerGuid && !Combat.WeaponCombat.AwaitingSweep(session, attempt)
                                && Creatures.Strike(session, target, damage, CombatRange));
                    }
                    catch (Exception e)
                    {
                        // An attack rule that throws must not cost the cast its answer: the client waits for every cast it
                        // sent and refuses all further ones until it hears back (stuck "casting"; bughunt-combat.md B1).
                        log.Error(e, $"{session.CharacterName} weapon cast {attempt.AbilityId}: the attack failed; the cast is still answered.");
                    }
                    log.Info($"{session.CharacterName} weapon cast {attempt.AbilityId} ({WeaponAttacks.KindOf(attempt.AbilityId)} stage {stage}, {damage}, animation {swing?.Enter ?? 0}/{swing?.Release ?? 0}) at 0x{target:X}: {(hit ? "hit" : Combat.WeaponCombat.AwaitingSweep(session, attempt) ? "waiting for the client's sweep" : "missed")}.");
                    // A held channel ("Channel…": Unload, Torrent, Dark Embrace, Consecrate, the Recon volley, the blocking
                    // stances): confirmed with CastContinue and answered when the button is let go or the channel ends
                    // (Combat.WeaponCombat channel section); a CastSuccess now would end the client's channel.
                    if (Combat.WeaponCombat.ChannelOpened(session, attempt))
                    {
                        Combat.WeaponCombat.ContinueChannel(session, attempt, swing);
                        return;
                    }
                    Answer(session, attempt, animation: swing);
                    return;
                }
                if (attempt.AbilityId == HeroicMovementAbility)
                {
                    // Heroic movement (sprint): the movement itself is the client's. With the movement effects on it is
                    // a channelled cast that lasts while Shift is held (MovementEffects); otherwise the cast just needs
                    // its answer.
                    if (!MovementEffects.HandleCast(session, attempt))
                        Answer(session, attempt);
                    return;
                }
                // A boot's movement ability (Dash Soles' directions, Roll Wraps' rolls, ...: the boot's input group,
                // BootAbilities): like 326, the movement is the client's; answered while the boots are worn.
                if (BootAbilities.BootOf(attempt.AbilityId) is { } boot && session.Inventory.Items.Any(i =>
                        i.ItemDefinitionId == boot.ItemId && i.Container == Inventory.Inventory.EquippedContainer))
                {
                    // MovementEffects: Energy and cooldown, the channels (held until the key is let go), the charged
                    // leaps (answered at release: a CastSuccess now would end the charge) and the instant ones.
                    // Dash Soles / Roll Wraps: the evade animation in the cast's direction (BootAbilities.EvadeSelection,
                    // L168) in the answer, and to the players near.
                    uint evade = MovementEffects.Enabled ? BootAbilities.EvadeSelection(attempt.AbilityId) : 0;
                    if (!MovementEffects.HandleCast(session, attempt))
                    {
                        if (evade != 0)
                        {
                            Answer(session, attempt, animation: new WeaponAttacks.Animation(evade, 0, 0));
                            Emotes.Play(session, evade, null, includeSelf: false, PlayerManager.InZone(session.ZoneId));
                        }
                        else
                            Answer(session, attempt);
                    }
                    return;
                }
                // Still answer: the client waits for every cast it sent ("cast pending") and refuses all further
                // casts as "on cooldown" until it hears back (e.g. a sickle swing sent just as the tool changed).
                log.Debug($"{session.CharacterName} cast ability {attempt.AbilityId} without an item that gives it.");
                Refuse(session, attempt);
                return;
            }

            // Combat gear (weapons in the hands, class armour, accessories): its abilities are attacks on the target,
            // or a melee swing at the aim point when nothing is targeted. Ability effects aren't in the client data
            // (AbilityEx.txt is empty), so every gear ability deals the base weapon damage for now.
            if (IsCombatGear(source))
            {
                ulong target = TargetGuid(attempt, session);
                var aim = new System.Numerics.Vector3(attempt.TargetX, attempt.TargetY, attempt.TargetZ);
                if (Grief.EquipmentLocked(session))
                {
                    log.Info($"{session.CharacterName} gear ability {attempt.AbilityId}: refused, grief level {Grief.LevelOf(session)}.");
                    Refuse(session, attempt);
                    return;
                }
                if (!WeaponAttacks.PayEnergy(session, attempt.AbilityId))
                {
                    Refuse(session, attempt);
                    return;
                }
                uint damage = AttackDamage(session, attempt.AbilityId);
                // What others see is what the caster's own client is sent (audit 2026-10-18): this cast's answer carries no
                // animation, so the others get the six-shooters' aim and shot only when the caster holds a weapon of no
                // animation class (the Gunslinger's Six-Shooters, whose own 1067 comes here: the same look the weapon cast
                // above gives it); an armour or accessory ability with another weapon or none in hand showed the gun aim
                // to everyone else while the caster's own screen showed nothing.
                if (GearAttackLook(HeldWeapon(session)))
                    Emotes.ShowAttack(session, attempt.AimRay(session.Position) is var (ao, ad) ? ao + ad * 10f : aim);
                bool hit = InstancedGames.Hit(session, target, attempt.AimRay(session.Position), aim, damage, CombatRange)
                    || Encounters.Hit(session, target, attempt.AimRay(session.Position), aim, damage, CombatRange)
                    || (target != 0 && target != session.PlayerGuid && Creatures.Strike(session, target, damage, CombatRange))
                    || (attempt.AimRay(session.Position) is var (origin, dir) && Creatures.Shoot(session, origin, dir, damage, CombatRange))
                    || Creatures.Swing(session, aim, damage);
                log.Debug($"{session.CharacterName} gear ability {attempt.AbilityId} ({source.ItemDefinitionId}): {(hit ? "hit" : "missed")}.");
                Answer(session, attempt);
                return;
            }

            // Usable items with an effect of their own (potions, gadgets, beacons): Consumables decides whether one is used up.
            if (Consumables.Handles(attempt.AbilityId))
            {
                // A refused use (full health, already active, nowhere to put it) answers CastFail, which also takes
                // back the hotbar cooldown the client started for it; a use answers CastSuccess and the cooldown runs.
                if (Consumables.TryUse(session, source, attempt.AbilityId,
                        attempt.RingPoint ?? new System.Numerics.Vector3(attempt.TargetX, attempt.TargetY, attempt.TargetZ)))
                    Answer(session, attempt);
                else
                    Refuse(session, attempt);
                return;
            }

            // Harvest swings keep the tool's pace: the held-button client repeat sends casts far faster (about four a
            // second, two per swing), so swings that come sooner than the tool's interval are answered but do nothing.
            if (IsHarvestAbility(attempt.AbilityId) && TooSoon(session, source.ItemDefinitionId))
            {
                Answer(session, attempt);
                return;
            }

            bool used = !IsConsumable(source) || session.TakeItem(source.ItemDefinitionId, 1);

            if (used && IsPulverizer(attempt.AbilityId))
                Mine(session, source.ItemDefinitionId, attempt.RingPoint ?? new System.Numerics.Vector3(attempt.TargetX, attempt.TargetY, attempt.TargetZ), collect: false);
            // Others see the swing (their clients don't animate someone else's tool use by themselves).
            var swingAt = new System.Numerics.Vector3(attempt.TargetX, attempt.TargetY, attempt.TargetZ);
            if (used && (MiningAbilities.Contains(attempt.AbilityId) || IsPulverizer(attempt.AbilityId)))
                Emotes.ShowSwing(session, 226, swingAt);
            else if (used && ReapingAbilities.Contains(attempt.AbilityId))
                Emotes.ShowSwing(session, 256, swingAt);

            if (used && MiningAbilities.Contains(attempt.AbilityId))
                Mine(session, source.ItemDefinitionId, attempt.RingPoint ?? new System.Numerics.Vector3(attempt.TargetX, attempt.TargetY, attempt.TargetZ));
            // For axes and sickles the cast's target point is the player's own position; where the swing (the sickle's
            // cone) is aimed comes as the ring point, so a node is looked for there.
            var aimedAt = attempt.RingPoint ?? new System.Numerics.Vector3(attempt.TargetX, attempt.TargetY, attempt.TargetZ);
            // The chop plays (for the swinger and the others) only when a tree was hit: it used to play on anything the axe
            // swung at (the Spire, props), and the client plays the swing from this answer (trace/0695/axe-b-server.md).
            bool missed = false;
            if (used && LoggingAbilities.Contains(attempt.AbilityId))
            {
                missed = !Gathering.Chop(session, ChopTargetGuid(attempt, session), aimedAt, source.ItemDefinitionId);   // the axe's own perks (P4131)
                if (!missed)
                    Emotes.ShowSwing(session, 254, swingAt);
            }
            if (used && ReapingAbilities.Contains(attempt.AbilityId))
                Gathering.Reap(session, TargetGuid(attempt, session), aimedAt, source.ItemDefinitionId);
            if (used && ExtractorAbilities.Contains(attempt.AbilityId))
            {
                ulong node = TargetGuid(attempt, session);
                var at = new System.Numerics.Vector3(attempt.TargetX, attempt.TargetY, attempt.TargetZ);
                bool gathered = Gathering.IsNode(node) && (Gathering.Chop(session, node, at, source.ItemDefinitionId)
                    || Gathering.Reap(session, node, at, source.ItemDefinitionId));
                if (!gathered)
                    Mine(session, source.ItemDefinitionId, attempt.RingPoint ?? at);
                Emotes.ShowSwing(session, 226, at);
            }

            Answer(session, attempt, swung: used && IsHarvestAbility(attempt.AbilityId) && !missed);
        }

        /// <summary>The entity under the crosshair when the cast was made (cast tail +36), or 0.</summary>
        /// <summary>
        /// The entity a tool swing is aimed at: the guid in the cast (axes carry it), else the target the client set
        /// for the player (TargetBase RequestSetTarget; a sickle cast carries none but the plant under the cursor is
        /// targeted).
        /// </summary>
        private static ulong ChopTargetGuid(AbilityCastAttempt attempt, Player session)
        {
            // An axe cast names its tree; without one, the player's target counts only when it is a tree (else the tree
            // nearest the aim point is looked for: a creature or prop targeted earlier must not stand in for it).
            ulong guid = TargetGuid(attempt, session);
            return guid == session.CurrentTarget && !Gathering.IsNode(guid) ? 0 : guid;
        }

        private static ulong TargetGuid(AbilityCastAttempt attempt, Player session)
        {
            // Tail +36 is often 4 (or other tiny junk) when the client has no entity under the reticle; treating that as
            // a real guid blocked CurrentTarget and logged "at 0x4: missed" while aiming at a living creature.
            ulong inCast = attempt.Tail is { Length: >= 44 } tail ? BitConverter.ToUInt64(tail, 36) : 0;
            if (inCast > 0xFFFF)
                return inCast;
            return session.CurrentTarget;
        }

        /// <summary>How far gear abilities reach a targeted creature, metres.</summary>
        private const float CombatRange = 30f;

        /// <summary>Equipped gear whose abilities are combat ones: not a gathering tool, not a grappling hook or glider.</summary>
        private static bool IsCombatGear(CharacterItemModel item)
            => item.Container == Inventory.Inventory.EquippedContainer
               && ItemDefinitionManager.Get(item.ItemDefinitionId) is { } d && d.EquipSlotId is 2 or 3 or 8
               && !d.Abilities.Any(a => IsHarvestAbility(a.AbilityId));

        /// <summary>
        /// Items used up by their ability: anything that isn't equipment.
        /// </summary>
        private static bool IsConsumable(CharacterItemModel item)
            => ItemDefinitionManager.Get(item.ItemDefinitionId) is { EquipSlotId: 0 };
    }
}

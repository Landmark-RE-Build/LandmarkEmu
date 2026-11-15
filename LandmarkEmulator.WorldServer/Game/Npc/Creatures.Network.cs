// Creatures.Network.cs: part of the partial class Creatures (main file: Creatures.cs).
//
// Packet building and sending for creatures: the full NPC packet, weapons, the boss display, the Life resource and hit
// points, combat events, animation states and plays, movement bodies and their signed writer.

namespace LandmarkEmulator.WorldServer.Game.Npc
{
    public static partial class Creatures
    {
        /// <summary>LightweightToFullNpc (0x26/0x5C) for a creature: its transient id and disposition (<see cref="SendFull"/>).</summary>
        private static PlayerUpdateLightweightToFullNpc BuildFull(Creature c)
            => new() { TransientId = c.TransientId, Disposition = DispositionOf(c) };

        /// <summary>
        /// FullCharacterDataRequest for a creature: LightweightToFullNpc (0x26/0x5C) by its transient id, so the client turns
        /// the lightweight entity into a full one. False when the guid isn't one of ours.
        /// <para>
        /// The packet carries the creature's disposition (+0x90 → entity +0x147c, <see cref="DispositionOf"/>), which decides
        /// its nameplate colour and whether the client treats it as hostile (OPEN-LEADS L98, trace/0695/full-npc-695.md).
        /// The client asks once per entity, for the nearest ones (FUN_142ee8540: at most 50 full entities, 10 requests a
        /// frame), so this costs nothing extra: the value rides in a packet that is sent anyway.
        /// </para>
        /// </summary>
        public static bool SendFull(Player session, ulong guid)
        {
            if (Find(guid) is not Creature c)
                return false;
            session.EnqueueMessage(BuildFull(c));
            session.FullNpcs[guid] = c.TransientId;
            // Its Life again: the full data first clears every resource of the entity on the client (FUN_142d532f0 →
            // FUN_143b8aef0) [P], which took away the Life SendSpawn gave it, so requirement 21 "NPC Combatant" failed and
            // the creature had no name or health bar until a hit or the leash heal sent Life again (player report
            // 2026-10-31: bars only on creatures they had aggro'd and run from; trace/0695/healthbar-c-npc.md). Within
            // LifeRange only (SyncLife).
            SyncLife(session, c, fresh: true);
            // [I] Weapon / NPC anim state once more after the full data: the selection only takes when the client's actor
            // has its animation network (FUN_142dfc010 asks the actor for it, vtable +0x468), which a just-spawned entity
            // may not have yet; the client asks for full data a frame or two later (FUN_142ee8540). Live re-sends 502 then
            // too (5Iewo: often two RequestAnimationSelection per guid).
            SendNpcAnimState(session, c);
            // [I] Its mood and stance once more for the same reason.
            SendPose(session, c);
            // Its weapon in hand (CreatureWeapons; on by default): only now, as the slot packet finds full entities only.
            // Bows also get a quiver (outer 2 / attach 11) per Courage capture + agent-creature-quiver.md.
            if (WeaponShown(c) is CreatureWeapons.Weapon weapon)
                foreach (var packet in CreatureWeapons.Messages(c.Guid, weapon))
                    session.EnqueueMessage(packet);
            return true;
        }

        /// <summary>
        /// The creature's weapon (dev override, else its kind's while CreatureWeapons is on: its creature prop's row, else its
        /// model's default); null = none.
        /// </summary>
        private static CreatureWeapons.Weapon WeaponOf(Creature c)
            => c.WeaponOverridden ? c.WeaponOverride : CreatureWeapons.For(c.Kind.Prop, c.Kind.Model);

        /// <summary>
        /// The weapon to show in the creature's hand: a story creature's only while its weapons are Equipped (Sheathed =
        /// the hand empty [I]: the Story Node's "Weapon Visuals" pair, live's look not recorded); others always.
        /// </summary>
        private static CreatureWeapons.Weapon WeaponShown(Creature c)
            => !c.Story || c.WeaponsEquipped ? WeaponOf(c) : null;

        /// <summary>
        /// Sends the creature's hand (its shown weapon, or empty) to every player that has it as a full entity
        /// (<see cref="CreatureWeapons"/>: the slot packet reaches full entities only; the others get it with their full
        /// data). Nothing when the creature has no weapon at all.
        /// </summary>
        private static void SendWeapon(Creature c, bool always = false)
        {
            if (!always && WeaponOf(c) == null)
                return;
            var packets = CreatureWeapons.Messages(c.Guid, WeaponShown(c)).ToList();
            foreach (Player s in ViewersOf(c))
                if (IsFullFor(s, c.Guid))
                    foreach (var message in packets)
                        s.EnqueueMessage(message);
        }

        /// <summary>
        /// Combat EnableBossDisplay (<see cref="CombatEnableBossDisplay"/>, 0x24 sub 0x0A; reader FUN_14331c160, handler
        /// FUN_14331e620): {u64 entity, bool on}. On sets the entity's boss flag (+0x1454 bit 0x2) and lists it in the
        /// entity manager's boss list (+0x281e0). The client's entity removal (FUN_142ee4d70) only unlists flag-0x8
        /// entities, so a boss must be switched off before it leaves a player's view and before that player re-zones,
        /// or the list keeps a dangling entity and the client crashes (seen 2026-10-11 at a re-zone).
        /// </summary>
        private static void SendBossDisplay(Player session, ulong guid, bool on)
            => session.Send(new CombatEnableBossDisplay { Entity = guid, On = on });

        /// <summary>
        /// Before a re-zone: switches off every boss display the player has (the re-zone tears the entities down).
        /// Returns whether there was one, so the zoning can wait a moment.
        /// </summary>
        public static bool ClearBossDisplays(Player session)
        {
            HashSet<ulong> shown;
            lock (bossesShown)
                if (!bossesShown.Remove(session, out shown) || shown.Count == 0)
                    return false;
            foreach (ulong guid in shown)
                SendBossDisplay(session, guid, false);
            return true;
        }

        /// <summary>The player left the world.</summary>
        public static void ForgetBosses(Player session)
        {
            lock (bossesShown)
                bossesShown.Remove(session);
        }

        /// <summary>
        /// The creature's Life resource on one player's client. The client gives an NPC its name and health indicator
        /// (HUDIndicatorSettings type 13 → indicator 22 "Npc") only when requirement 21 "NPC Combatant" holds; checked
        /// live (2026-10-11): NotPlayer, NotProp and TargetNotPropProfile pass, TargetCanBeHarmed fails until the entity
        /// has a Health resource: ClientRequirementTargetMaxHealth (FUN_143656820) reads resource type 1's maximum from
        /// the entity's resource container (+0x4268). A resource's maximum comes from Resources.txt, so the Life row
        /// whose maximum is closest above the creature's (<see cref="LifeRow"/>) is used and the value scaled to it.
        /// </summary>
        /// <remarks>
        /// Only within <see cref="LifeRange"/> (trace/0695/healthbar-range.md): the client draws a creature's health bar at
        /// any distance once the entity has a Life record — the Npc indicator fades only the name, 25 → 100 m
        /// (FUN_143727270), and nothing on the client drops a record by distance (PACKET_BROADCAST_RANGE is loaded at
        /// ResourceDefinition +0x84 and never read) [P]. Creatures stream out to ~300 m (caverns 150 / 200 m), so every
        /// streamed creature showed a bar far beyond where live's did (player report 2026-10-31); live's footage shows
        /// full bars out to about where the names fade [P frames, I distances]. A player gets the Life when they come
        /// within the range and loses it (ResourcesBase sub 1 with no records, <see cref="CharacterResources.ClearFor"/>)
        /// when they move <see cref="LifeRangeSlack"/> beyond it; in between only changes are sent.
        /// </remarks>
        /// <param name="fresh">The client holds no record (a new entity, or its full data just wiped them).</param>
        private static void SyncLife(Player session, Creature c, bool fresh = false)
        {
            (uint row, uint max) = LifeRow(c.Kind.MaxHealth);
            if (row == 0)
                return;
            uint value = (uint)Math.Round((double)c.Health * max / Math.Max(1u, c.Kind.MaxHealth));
            // Bosses keep theirs at any distance until the boss display's use of Life is traced (open lead).
            bool near = LifeRange <= 0 || c.Boss;
            lock (lifeShown)
            {
                if (!lifeShown.TryGetValue(session, out Dictionary<ulong, uint> held))
                    lifeShown[session] = held = new Dictionary<ulong, uint>();
                if (fresh)
                    held.Remove(c.Guid);
                bool shown = held.TryGetValue(c.Guid, out uint last);
                if (!near)
                {
                    float range = Math.Max(LifeRange, MinLifeRange);
                    float distance = Vector3.Distance(session.Position, c.Position);
                    near = distance <= range || (shown && distance <= range + LifeRangeSlack);
                }
                if (near)
                {
                    if (shown && last == value)
                        return;
                    held[c.Guid] = value;
                }
                else if (!shown || !held.Remove(c.Guid))
                    return;
            }
            if (near)
                CharacterResources.SendFor(session, c.Guid, row, CharacterResources.LifeType, value);
            else
                CharacterResources.ClearFor(session, c.Guid);
        }

        /// <summary>A Life is taken back only this far beyond <see cref="LifeRange"/>, so a bar does not flicker at the edge.</summary>
        private const float LifeRangeSlack = 10f;

        /// <summary>
        /// The smallest range used (a <see cref="LifeRange"/> above 0 counts as at least this): the client's
        /// TargetLocking.MaxLockDistance (50). Its per-frame lock check (FUN_14332d590) reads the target's Life fraction
        /// first, and a missing Life record reads 0 = dead, so a locked creature without Life is dropped at once [P]
        /// (review of 38cac522).
        /// </summary>
        private const float MinLifeRange = 50f;

        /// <summary>The creature left the player's view (its entity and records are gone on their client).</summary>
        private static void ForgetLife(Player session, ulong guid)
        {
            lock (lifeShown)
                if (lifeShown.TryGetValue(session, out Dictionary<ulong, uint> held))
                    held.Remove(guid);
        }

        /// <summary>
        /// Once a second after streaming: every creature the player has gets its Life when they came within range, loses it
        /// when they left, and gets a changed value (regeneration, healers) — nothing when nothing changed.
        /// </summary>
        private static void SyncShownLife(Player session)
        {
            var shown = new List<Creature>();
            lock (sync)
            {
                if (sent.TryGetValue(session, out HashSet<long> keys))
                    foreach (long key in keys)
                        if (regions.TryGetValue(key, out Creature[] region))
                            shown.AddRange(region.Where(c => c.State != State.Dead && !c.Deep));
                if (cavernsSent.TryGetValue(session, out HashSet<int> caverns))
                    foreach (int index in caverns)
                        if (cavernGroups.TryGetValue(index, out Creature[] group))
                            shown.AddRange(group.Where(c => c.State != State.Dead));
                if (deepStorySent.TryGetValue(session, out HashSet<ulong> deep) && deep.Count > 0)
                    shown.AddRange(regions.Values.SelectMany(r => r).Where(c => c.Deep && c.State != State.Dead && deep.Contains(c.Guid)));
            }
            foreach (Creature c in shown)
                SyncLife(session, c);
        }

        private static List<(uint Row, uint Max)> lifeRows;

        /// <summary>Resources.txt Life rows (type 1, name "Life"): the one with the smallest maximum ≥ <paramref name="max"/>.</summary>
        private static (uint Row, uint Max) LifeRow(uint max)
        {
            lifeRows ??= ReadLifeRows();
            return lifeRows.FirstOrDefault(r => r.Max >= max) is var hit && hit.Row != 0 ? hit
                : lifeRows.LastOrDefault();
        }

        /// <summary>
        /// The Life rows of Resources.txt (RESOURCE_TYPE 1, NAME_ID 558897 "Life", 0 &lt; MAX_VALUE &lt; 100000) as (ID,
        /// MAX_VALUE), smallest maximum first (equal ones in file order). Step S10 of the rework: read with
        /// <see cref="GameDataTables.Rows{T}"/>, columns by header name (cells 0, 1, 2 and 11 by index before); a cell that
        /// is missing or no number reads 0, as before.
        /// </summary>
        internal static List<(uint Row, uint Max)> ReadLifeRows() => GameDataTables.Rows<LifeResourceRow>()
            .Where(r => r.ResourceType == CharacterResources.LifeType && r.NameId == 558897 && r.MaxValue > 0 && r.MaxValue < 100000)
            .Select(r => (r.Id, r.MaxValue)).OrderBy(r => r.Item2).ToList();

        /// <summary>Resources.txt as the creature health bar reads it (lenient: a missing cell or one that is no number is 0).</summary>
        [ClientTable("Resources.txt", Lenient = true)]
        internal sealed class LifeResourceRow
        {
            public uint Id { get; set; }
            public uint ResourceType { get; set; }
            public uint NameId { get; set; }
            public uint MaxValue { get; set; }
        }

        /// <summary>PlayerUpdate 0x03 UpdateHitpoints {u64 guid, u32 current, u32 max, u32 damage}.</summary>
        private static PlayerUpdateUpdateHitpoints HitpointsBody(Creature c, uint damage)
            => new() { Guid = c.Guid, Current = c.Health, Max = c.Kind.MaxHealth, Damage = damage };

        /// <summary>
        /// PlayerUpdate 0x67 CombatResourceEvent (reader FUN_142b8e060; the PlayerUpdate dispatcher switches on sub - 1, so it is its case 0x66): u64
        /// source, u64 target, u64, i32 change (negative = damage), u32 resource type (1 health, 11 armour), u32, u32,
        /// u32, bool, u32. The client shows a floating number when the local player is the source or the target (it
        /// draws them only with its floating combat text on: console togglefloatingcombattext). Sent only to the player
        /// involved.
        /// </summary>
        /// <param name="abilityName">
        /// Text id of the ability that hit, the combat spam's [*Ability*] ("#Owns([*SourcePlayer*]) [*Ability*] hit YOU for
        /// [*Value*] damage.", CombatSpam row 1): the body u32 at +0x40 of the client's record (reader FUN_142c278c0), which
        /// the damage path FUN_14308e060 → FUN_14308de50 → FUN_142fe2240 hands to the spam builder FUN_142fe2840 as the name
        /// (Combat.CreatureAbilities). 0 = no name.
        /// </param>
        public static void SendCombatEvent(Player session, ulong source, ulong target, uint damage, uint abilityName = 0)
        {
            if (damage == 0)
                return;
            session.Send(new PlayerUpdatePlayerCombatResourceEvent
            {
                SourceGuid = source, TargetGuid = target, Change = -(int)damage, ResourceType = 1, AbilityName = abilityName,
            });
        }

        /// <summary>UpdateHitpoints to every viewer.</summary>
        private static void SendHitpoints(Creature c, uint damage)
        {
            ZonePacket packet = ZonePacket.Of(HitpointsBody(c, damage));
            foreach (Player s in ViewersOf(c))
            {
                s.Send(packet);
                SyncLife(s, c);
            }
        }

        /// <summary>
        /// AnimationSelection ids used on creatures:
        /// <list type="bullet">
        /// <item>4 "Ouch" — hit reaction MESSAGE.</item>
        /// <item>353 — fungus spawn idle (WeaponIdle 0); live 5nepi fungus guids. Same row as sheathed bipeds.</item>
        /// <item>356–358 Enter + 360–362 Release — NPC Class 1 / WeaponIdle melee (AttackIndex 0–2). An Enter alone leaves
        /// the actor in the wind-up pose (WeaponAttacks / Emotes.ShowSwing); Release must follow. Live biped combat is
        /// AbilityEffectStart-driven (5Iewo); our homemade path uses these pairs. Fungus arm reuses 360/361 (Release +
        /// AttackIndex 0/1) so Explode/Dud mesh runs during the fuse with 10918 — not at detonate after loot.</item>
        /// <item>502 — biped spawn weapon-ready (WeaponIdle 1); fungus pre-swell uses it for Agro Sequence1 on approach.</item>
        /// </list>
        /// </summary>
        private const uint AnimOuch = 4, AnimNpcReady = 502;
        /// <summary>Fiery Fungus MRN path (FINDINGS.md): spawn Stand, approach Agro, arm Explode/Dud Release.</summary>
        private const uint AnimFungusIdle = 353, AnimFungusArm = 502, AnimFungusExplode = 360, AnimFungusDud = 361;
        /// <summary>PlayBackSpeed 2.5 — rushes Agro Sequence1 Breaks on approach pre-swell.</summary>
        private const uint AnimFungusPlayFast = 838;
        private const int NpcMeleeReleaseMs = 350;

        /// <summary>
        /// An NPC's weapon visuals (Story Node row 41 "Weapon Visuals" 577234: Equipped 577235 / Sheathed 577236; spawner
        /// row 40 "Spawn With Weapons Equipped" 577229; Links 577074 / 577075 "...Have this creature equip / unequip their
        /// weapon." and 577237 "...Set this creature's weapon visuals."): the only two AnimationSelection rows that set the
        /// network's <c>NPC</c> flag apart from 502, and a pair (AnimationSelectionVariables, same in 0.589 and 0.695):
        /// <list type="bullet">
        /// <item>352 (MESSAGE "WeaponEnd", a request the player network has): WeaponIdle 1, Class 1, NPC 1 — Equipped.
        /// Class 1 with WeaponIdle 1 is what the NPC attack selections 356-359 / 364 / 781 set too.</item>
        /// <item>353 (no message): WeaponIdle 0, Class 0, NPC 1 — Sheathed, the variables' resting values.</item>
        /// <item>502 (no message): WeaponIdle 1, NPC 1, OnGround 0 — live spawn default for combat NPCs (see above).</item>
        /// </list>
        /// [P] the client side: AbilityPlayAnim's handler (0.695 FUN_142e1b9d0) plays the selection on the entity
        /// (FUN_142dfc010 → AnimationSelectionManagerBase::PlayAnim FUN_143d95d40, which sets each of the row's variables
        /// on the actor, then sends its message); in PlayerAnimationNetwork64.mrn the switch StandPoses|Idle_Stand_2 (node
        /// 10167) reads ControlParameters|WeaponIdle and picks Stand (0) or Weapon1 (1), the weapon-ready idle (decoded
        /// with the NodeDef layout of trace/systems/social.md). The same variable is what a held weapon's actor sets on a
        /// player (Wield_*.adr AnimationEnumeration hash −1452685539 = one-at-a-time "WeaponIdle" = 1).
        /// [I, strong] that live's Equipped / Sheathed were exactly these two rows (no client code names them; they are the
        /// only NPC weapon pair). The weapon model itself is not sent: OPEN-LEADS L95. Two carriers would attach one to a
        /// creature [P]: the full NPC data's attachment list (LightweightToFullNpc +0x28, CharacterAttachmentData reader
        /// FUN_142c185c0 = model / texture alias / tint alias / decal strings, u32 tint, u32 composite effect, u32 slot,
        /// u32, bool; applied by FUN_142e9a050) and EquipmentSetCharacterEquipmentSlot (0xCB, handler FUN_142e42da0: the
        /// entity by guid through FUN_142cd1cb0 → FUN_142f85390, the table full NPCs are in, profile id must be set);
        /// both end in the per-slot attach FUN_142ebd620. What the client does not have is which weapon each creature
        /// held: the creature actors carry none (PCNPC / Skeleton / Slaug / Kobold .adr: empty EquipType and
        /// ChildAttachSlotsEx, no Wield_* reference), and no table ties a creature or its model to a Wield_*.adr
        /// (ArtSourceActors lists the weapon actors only; LootPinata's Wield_* rows are dropped items). Live's per-creature
        /// weapon was server data (the wiki's creature pages name some: Barren Flameblade "Uses a flaming greatsword").
        /// </summary>
        public const uint AnimNpcWeaponsEquipped = 352, AnimNpcWeaponsSheathed = 353;

        /// <summary>
        /// Puts the creature's actor into the live NPC anim baseline for one viewer: story Equipped → 352, else 502;
        /// Fiery Fungus → 353 idle, 502 if approach-agro'd, or 360/361 while the fuse is lit (FINDINGS.md); mines skip.
        /// RequestAnimationSelection so the client queues until the actor is ready (5Iewo; AbilityPlayAnim was never used
        /// for this). Called from <see cref="SendSpawn"/> and again from <see cref="SendFull"/> — on arm, Full must not
        /// re-send idle 353 over the Explode Release.
        /// </summary>
        private static void SendNpcAnimState(Player session, Creature c)
        {
            if (c.Kind.Style == Behaviour.Exploder)
            {
                if (c.Kind.Mine)
                    return;
                uint fungus = c.FuseAt != default
                    ? (c.Dud ? AnimFungusDud : AnimFungusExplode)
                    : (c.FungusAgro ? AnimFungusArm : AnimFungusIdle);
                session.Send(Emotes.SelectionBody(c.Guid, fungus, clearSit: false));
                return;
            }
            uint selection = c.Story && c.WeaponsEquipped ? AnimNpcWeaponsEquipped : AnimNpcReady;
            session.Send(Emotes.SelectionBody(c.Guid, selection, clearSit: false));
        }

        /// <summary>
        /// Faces <paramref name="towards"/> on the server (yaw + movement) so observers see the turn without relying on
        /// AbilityPlayAnim's heading rewrite.
        /// </summary>
        private static void FaceTowards(Creature c, Vector3 towards)
        {
            if (c.Kind.Style == Behaviour.Siege)
                return;
            float dx = towards.X - c.Position.X, dz = towards.Z - c.Position.Z;
            if (dx * dx + dz * dz > 0.25f)
            {
                c.Yaw = MathF.Atan2(dx, dz);
                SendMovement(c);
            }
        }

        /// <summary>
        /// Homemade NPC melee: Class 1 Enter then its Release (Emotes.ShowSwing / WeaponAttacks). Cycles AttackIndex 0–2.
        /// </summary>
        private static void PlayNpcSwing(Creature c, Vector3 towards)
        {
            FaceTowards(c, towards);
            (uint enter, uint release) = NpcMeleeSwings[c.AttackCombo % NpcMeleeSwings.Length];
            c.AttackCombo = (byte)((c.AttackCombo + 1) % NpcMeleeSwings.Length);
            PlaySelection(c, enter);
            ulong guid = c.Guid;
            GameClock.Delay(NpcMeleeReleaseMs).ContinueWith(_ =>
            {
                if (Find(guid) is not Creature still || still.State == State.Dead)
                    return;
                PlaySelection(still, release);
            });
        }

        /// <summary>
        /// Fiery Fungus approach Agro: WeaponIdle 1 → Stand Switch1 → Sequence1 (Stand_Break → AttackIdle), sped up.
        /// The fuse's mesh grow-then-pop is <see cref="PlayFungusBurst"/> (Release → Explode/Dud), not this path.
        /// </summary>
        private static void PlayFungusInflate(Creature c, Vector3 towards)
        {
            FaceTowards(c, towards);
            PlaySelection(c, AnimFungusArm);
            PlaySelection(c, AnimFungusPlayFast);
        }

        /// <summary>
        /// Fiery Fungus arm burst: MESSAGE Release + AttackIndex 0/1 → Explode_01 / Dud_01 (grow-then-pop during fuse).
        /// </summary>
        private static void PlayFungusBurst(Creature c, Vector3 towards, bool dud)
        {
            FaceTowards(c, towards);
            PlaySelection(c, dud ? AnimFungusDud : AnimFungusExplode);
        }

        /// <summary>RequestAnimationSelection for one selection (no facing); used by swings, Ouch, story poses.</summary>
        private static void PlaySelection(Creature c, uint animation)
        {
            ViewersOf(c).SendToAll(Emotes.SelectionBody(c.Guid, animation, clearSit: false));
        }

        /// <summary>
        /// Plays an AnimationSelection on a creature for its viewers. Uses
        /// <see cref="ZoneMessageOpcode.PlayerUpdateRequestAnimationSelectionWire"/> (0x26/0x65), not AbilityPlayAnim:
        /// the latter always turns the actor toward a point and drops the play when the client actor is not ready yet
        /// (FUN_142dfc010 fails with no queue). RequestAnimationSelection plays the same selection (FUN_142dfc010) and
        /// queues until the actor is ready (case 100 → FUN_142e977b0) — the path player emotes use (Emotes.Play,
        /// docs/protocol.md). Facing is applied on the server (yaw + movement) so observers still see the creature turn.
        /// </summary>
        private static void PlayAnim(Creature c, uint animation, Vector3 towards)
        {
            if (c.Kind.Style == Behaviour.Siege)
                towards = Ahead(c);
            else
                FaceTowards(c, towards);
            PlaySelection(c, animation);
        }

        /// <summary>The AbilityPlayAnim for one creature (see <see cref="PlayAnim"/>).</summary>
        private static AbilityPlayAnim PlayAnimMessage(Creature c, uint animation, Vector3 towards)
        {
            // A siege engine faces one way only (P5728): whatever it plays (fire, Ouch), it faces ahead.
            if (c.Kind.Style == Behaviour.Siege)
                towards = Ahead(c);
            return new AbilityPlayAnim { Entity = c.Guid, Animation = animation, Towards = towards };
        }

        /// <summary>
        /// Position 0x7F with a full movement body (type 0, server clock, version 1; position in the remote frame,
        /// i.e. local + zone origin / 10, rotation, zero velocity and extras, then the flag tail every client sends).
        /// </summary>
        private static void SendMovement(Creature c)
        {
            byte[] movement = MovementBody(c.Position, c.Yaw, c.Velocity);
            foreach (Player s in ViewersOf(c))
                Network.MovementFanout.Queue(s.Session, c.TransientId, movement);
        }

        /// <summary>A full type-0 movement body for a position, heading and velocity (see <see cref="SendMovement"/>).</summary>
        public static byte[] MovementBody(Vector3 position, float yaw, Vector3 velocity)
            => MovementBody(position, new Quaternion(0f, MathF.Sin(yaw / 2), 0f, MathF.Cos(yaw / 2)), velocity);

        /// <summary>
        /// A full type-0 movement body with a whole rotation (x, y, z, w at precision 5, the order the yaw form fills):
        /// for entities that turn about any axis — a moving platform turned by its docks (Props.Platforms, P1537). The
        /// bytes are the movement codec's (<see cref="MovementFrame.Full"/>, rewrite step W3.3), stamped with the server
        /// clock. Local frame, as clients send and receive player movement (adding the zone origin put the target millions
        /// of metres away and the client ignored the update: kobolds never moved on screen).
        /// </summary>
        public static byte[] MovementBody(Vector3 position, Quaternion rotation, Vector3 velocity)
            => MovementFrame.Full((uint)ServerClock.Milliseconds, position, rotation, velocity).Bytes;
    }
}

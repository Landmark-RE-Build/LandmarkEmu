// CasterInfo.cs: the abilities' caster info (rewrite step H3b; docs/refactor-plan.md "Handlers"): the captured
// CasterInfoReply bodies with the travel cooldowns written in, a weapon attack's reply, and the answer to the client's
// CasterInfoRequest (Ability 0x27 sub 2). Moved verbatim from Network/Handlers/Combat/AbilityHandler, which calls
// Answer; the captured hex bodies stay until the packet steps replace them here.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    /// <summary>
    /// Caster info (AbilityCasterInfoReply): what the client must know about an ability (range, cast time, costs) before
    /// it uses it; see <see cref="Answer"/>.
    /// </summary>
    public static class CasterInfo
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        // Live-captured CasterInfoReply bodies (lightstone 221 and others); other abilities are built from item data.
        private static readonly Dictionary<uint, string> capturedCasterInfo = new()
        {
            [221] = "DD-00-00-00-5F-5E-B0-DF-02-00-00-00-00-00-00-00-00-00-00-00-00-00-00-F0-41-00-00-00-00-00-00-00-00-00-00-00-00-F7-89-08-00-00-00-00-F0-41-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-DD-00-00-00-01-01-00-00-00-00-F5-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-4B-98-08-00-01-00-00-00-00-00-00-00-01-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-01-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00",
            [1098] = "4A-04-00-00-5F-5E-B0-DF-02-00-00-00-00-00-00-00-01-00-00-00-00-00-00-70-42-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-4A-04-00-00-01-01-00-00-80-3F-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-01-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-01-00-00-01-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00",
            [326] = "46-01-00-00-5F-5E-B0-DF-02-00-00-00-00-00-00-00-00-00-00-00-00-00-00-F0-41-00-00-00-00-00-00-00-00-00-00-00-00-F7-89-08-00-00-00-00-F0-41-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-DD-00-00-00-01-01-00-00-00-00-F5-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-4B-98-08-00-01-00-00-00-00-00-00-00-01-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-01-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00",
            [1122] = "62-04-00-00-5F-5E-B0-DF-02-00-00-00-00-00-00-00-00-00-00-00-00-00-00-F0-41-00-00-00-00-00-00-00-00-00-00-00-00-F7-89-08-00-00-00-00-F0-41-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-DD-00-00-00-01-01-00-00-00-00-F5-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-4B-98-08-00-01-00-00-00-00-00-00-00-01-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-01-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00-00",
        };

        static CasterInfo()
        {
            // 186: the build-mode tool's default ability (asked for every second inside a claim) and Travel to My Site.
            // Not in the client's tables; answered with the 1098 (Cozy Campfire) layout. Its +0x70 is the cooldown, not a
            // range (store FUN_142e187a0 → record +0x14c, L182): CapturedCasterInfo writes the travel setting there (L188).
            string template = capturedCasterInfo[1098];
            capturedCasterInfo[186] = "BA-00-00-00" + template.Substring(11).Replace("4A-04-00-00", "BA-00-00-00");
            // 185: Travel → Spire, same layout.
            capturedCasterInfo[185] = "B9-00-00-00" + template.Substring(11).Replace("4A-04-00-00", "B9-00-00-00");
            // 187: Travel → My Friends.
            capturedCasterInfo[187] = "BB-00-00-00" + template.Substring(11).Replace("4A-04-00-00", "BB-00-00-00");
        }

        /// <summary>
        /// Sends the travel abilities' caster info unasked (185 Spire, 186 own site, 187 a friend). The client asks for
        /// 185/186 itself from the Travel window, but the friends right-click menu's "Teleport to Friend"
        /// (Lua Ui.TeleportToFriend) only casts 187 when its caster info is already known, and never requests it.
        /// </summary>
        public static void SendTravelCasterInfo(Player session)
        {
            foreach (uint ability in Game.Combat.Abilities.TravelAbilities)
                session.Send(Captured(CapturedCasterInfo(ability)));
        }

        /// <summary>Only 187's caster info again (the friend teleport cooldown changed at run time: dev "friendtpcooldown").</summary>
        public static void SendFriendTeleportCasterInfo(Player session)
            => session.Send(Captured(CapturedCasterInfo(Game.Combat.Abilities.FriendTeleportAbility)));

        /// <summary>
        /// Where the reply's u32 / f32 +0x70 sits in the body: after u32 id +0x18, u32 kind +0x1c, u32 +0x20, u32 +0x24,
        /// bool +0x28, u32 +0x2c (0.695 reader FUN_142e016b0) [P]. The store FUN_142e187a0 copies it to the ability
        /// record's +0x14c, the cooldown in seconds.
        /// </summary>
        public const int CasterInfoCooldownAt = 21;

        /// <summary>
        /// A captured (or patched) caster-info body as the model it decodes to (<see cref="AbilityCasterInfoReply"/> reads
        /// every byte of the layout, so the model writes the same body back).
        /// </summary>
        private static AbilityCasterInfoReply Captured(byte[] body)
            => ZoneMessage.TryRead(body, out AbilityCasterInfoReply reply) ? reply
                : throw new InvalidDataException("a captured caster-info body does not read as AbilityCasterInfoReply");

        /// <summary>
        /// A captured / derived caster info body. 187 (Travel to a friend) carries the friend teleport cooldown
        /// (Abilities.FriendTeleportCooldownSeconds) in +0x70 instead of the 1098 capture's 60 s: the client's own
        /// Ui.TeleportToFriend (FUN_1435c91f0) refuses while it runs and prints AbilityCastError.OnCooldown 562080
        /// itself (OPEN-LEADS L182; Abilities.FriendTeleportCooldownSeconds for the record fields). Null for an ability
        /// with no captured body.
        /// </summary>
        public static byte[] CapturedCasterInfo(uint ability)
        {
            if (!capturedCasterInfo.TryGetValue(ability, out string hex))
                return null;
            byte[] body = Convert.FromHexString(hex.Replace("-", ""));
            if (ability == Game.Combat.Abilities.FriendTeleportAbility)
                BitConverter.GetBytes((float)Game.Combat.Abilities.FriendTeleportCooldownSeconds).CopyTo(body, CasterInfoCooldownAt);
            // Spire / My Site: the setting TravelCooldownSeconds (0 = live 2016) instead of the campfire capture's 60 s
            // (OPEN-LEADS L188, Abilities.TravelCooldownSeconds).
            else if (Game.Combat.Abilities.HasTravelCooldown(ability))
                BitConverter.GetBytes((float)Game.Combat.Abilities.TravelCooldownSeconds).CopyTo(body, CasterInfoCooldownAt);
            return body;
        }

        /// <summary>
        /// Names for weapon combo abilities, which no item lists and the client's ability tables don't name (tooltips said
        /// "Ability Name Not Found"), by the button they're cast with (<see cref="Game.Combat.WeaponAttacks.KindOf"/>, from
        /// InputActionGroupEntries): basic and its combo stages (760, 816...) "Basic Attack" 565568, power and its stages
        /// (761, 1181, 1182...) "Power Attack" 565569, the special / E attack "Tertiary" 565570 (the client's attack-slot
        /// names next to them in the text table).
        /// </summary>
        private static uint ComboName(uint ability) => Game.Combat.WeaponAttacks.KindOf(ability) switch
        {
            Game.Combat.WeaponAttacks.Kind.Basic or Game.Combat.WeaponAttacks.Kind.BasicCombo => 565568,
            Game.Combat.WeaponAttacks.Kind.Power or Game.Combat.WeaponAttacks.Kind.PowerCombo => 565569,
            Game.Combat.WeaponAttacks.Kind.Special => 565570,
            _ => 0
        };

        /// <summary>
        /// A weapon cast id's caster info for the held weapon: short cast and recovery so combos chain, the attack's
        /// Energy cost (resource type 2, Mana: the client checks it itself before casting, "AbilityCastError.NoMana",
        /// code 3), and the weapon's own attack name and description (Combat.WeaponCombat.Describe: e.g. "Basic Attack:
        /// Shatter" for the Staff of Frozen Sorrow; Frenzy shortens the cast, Supercharge raises the cost). The client
        /// overwrites its cached entry with every reply (FUN_142d7a7d0), so this is sent again when the weapon or those
        /// states change.
        /// </summary>
        public static AbilityCasterInfoReply WeaponAttackInfo(Player session, Game.Inventory.ItemDefinitionManager.ItemDefinition weapon,
            uint abilityId)
        {
            var reply = Game.Combat.Abilities.BuildItemAbilityInfo(weapon,
                new Game.Inventory.ItemDefinitionManager.ItemAbility(abilityId, 0, "", ""));
            // The client ends the attack's animation with ActiveTimeEnd (selection 510, STOPS_CURRENT_SELECTION) one
            // cast time after the cast success (measured: 401 ms with 0.4 s, re/test/scenarios/adhoc/castanim). With
            // 0.4 s it stopped the strike ~50-130 ms in. The cast time is long enough for this weapon's latest strike
            // (Release at the selection's AttackTime) plus its motion; the recovery stays short so combos chain.
            reply.CastTime = Math.Max(0.4f, Game.Combat.WeaponAttacks.StrikeWindowSeconds(weapon, abilityId));
            reply.RecoveryTime = 0.1f;
            reply.MaxRange = 4f;
            if (Game.Combat.WeaponCombat.SendKeywords)
                reply.Keywords = Game.Combat.WeaponCombat.KeywordsOf(weapon, abilityId);
            uint cost = Game.Combat.WeaponAttacks.EnergyCost(abilityId);
            if (cost > 0)
            {
                reply.CostResource = 2;
                reply.CostAmount = cost;
                reply.IgnoreCostPool = false;
            }
            if (ComboName(abilityId) is uint comboName and not 0)
            {
                reply.NameId = comboName;
                reply.DescriptionId = 0;
            }
            Game.Combat.WeaponCombat.Describe(session, weapon, abilityId, reply);
            return reply;
        }

        /// <summary>
        /// CasterInfoRequest (Abilities 0x27 sub 2 {u32 ability}): the client won't use an ability (tools, weapons, travel)
        /// until it knows its range, cast time and costs. Answered from captured bodies (lightstone, campfire, travel),
        /// from the held item's ability data, for weapon combos with a short melee template, or with the generic layout.
        /// The client keeps asking until it gets an answer.
        /// </summary>
        public static void Answer(Player session, AbilityCasterInfoRequest abilityRequest)
        {
            uint abilityId = abilityRequest.AbilityId;
            if (abilityId == Game.Combat.Abilities.HeroicMovementAbility)
            {
                // Shift (input action HeroicMovement) casts 326. The captured reply under that id carried the Lightstone's
                // name and long timings, so the client refused every press with "ability on cooldown": answer it with no
                // cast, recovery or cost (the Energy check is the client's own, see CharacterResources); with the movement
                // effects on, MovementEffects.Describe makes it a channelled cast (kind 0x216b5dcb, held with Shift).
                var heroic = Game.Combat.Abilities.BuildItemAbilityInfo(
                    new Game.Inventory.ItemDefinitionManager.ItemDefinition { NameId = Game.Combat.Abilities.HeroicMovementName },
                    new Game.Inventory.ItemDefinitionManager.ItemAbility(abilityId, 0, "", ""));
                heroic.CastTime = 0f;
                heroic.RecoveryTime = 0f;
                heroic.Ua0 = 0;
                // The sprint itself: the client runs it from the reply's ClientExecutedEffectData (L160); a channelled cast
                // while Shift is held (L168).
                Game.Combat.MovementEffects.Describe(heroic);
                session.Send(heroic);
                return;
            }
            if (CapturedCasterInfo(abilityId) is byte[] captured)
            {
                session.Send(Captured(captured));
                return;
            }

            var source = Game.Inventory.ItemDefinitionManager.FindAbility(abilityId);
            if (source == null && Game.Combat.BootAbilities.BootOf(abilityId) is { } boot)
            {
                // A boot's movement ability that no item lists (Dash Soles' directions, Roll Wraps' 1207-1214): instant,
                // like 326, named after the boot (Roll Wraps: 577207 "Roll").
                uint bootName = boot.ItemId == Game.Combat.BootAbilities.RollWraps ? Game.Combat.BootAbilities.RollName
                    : Game.Inventory.ItemDefinitionManager.Get(boot.ItemId)?.NameId ?? 0;
                var move = Game.Combat.Abilities.BuildItemAbilityInfo(
                    new Game.Inventory.ItemDefinitionManager.ItemDefinition { NameId = bootName },
                    new Game.Inventory.ItemDefinitionManager.ItemAbility(abilityId, 0, "", ""));
                move.CastTime = 0f;
                move.RecoveryTime = 0f;
                move.Ua0 = 0;
                // The jump / glide / sprint: ClientExecutedEffectData the client runs; the leaps are charged casts (L160);
                // Immediate Delivery and Endless Breeze channelled; Energy, cooldowns and cast times (L168).
                Game.Combat.MovementEffects.Describe(move);
                session.Send(move);
                return;
            }
            if (source == null)
            {
                // Weapon combo abilities (e.g. 760/761/816/1181/1182 for axes) aren't listed on items and the client's
                // AbilityEx table is empty (server data). Answer like an item ability (short cast, quick recovery, so a
                // combo can chain) of the weapon whose buttons send this id (Combat.WeaponInputs): the client asks for a
                // weapon's casts whenever its tooltip shows, held or in the bag, and describing them with the held weapon
                // gave a bag weapon the held one's attack names. Else the held weapon; otherwise the 1098 layout.
                if ((Game.Combat.WeaponInputs.OwnerOf(abilityId) ?? Game.Combat.Abilities.HeldWeapon(session)) is { } weapon)
                {
                    session.Send(WeaponAttackInfo(session, weapon, abilityId));
                    return;
                }
                if (ComboName(abilityId) is uint name and not 0)
                {
                    // Hovering a weapon in the bag: the tooltip lists its combo abilities by these names.
                    var named = Game.Combat.Abilities.BuildItemAbilityInfo(new Game.Inventory.ItemDefinitionManager.ItemDefinition { NameId = name },
                        new Game.Inventory.ItemDefinitionManager.ItemAbility(abilityId, 0, "", ""));
                    named.CastTime = 0.4f;
                    named.RecoveryTime = 0.1f;
                    named.MaxRange = 4f;
                    session.Send(named);
                    return;
                }
                string id = BitConverter.ToString(BitConverter.GetBytes(abilityId));
                string generic = id + capturedCasterInfo[1098].Substring(11).Replace("4A-04-00-00", id);
                session.Send(Captured(Convert.FromHexString(generic.Replace("-", ""))));
                log.Info($"Caster info for ability {abilityId} answered with the generic layout.");
                return;
            }
            session.Send(Game.Combat.Abilities.BuildItemAbilityInfo(source.Value.Item, source.Value.Ability));
        }
    }
}

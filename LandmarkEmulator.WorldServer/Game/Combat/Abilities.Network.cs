// Abilities.Network.cs: part of the partial class Abilities (main file: Abilities.cs).
//
// Packet building and sending for item abilities: the CasterInfoReply for an item's ability, and the answers to a cast
// (CastSuccess, charged releases, CastFail, AbilityEnd) with the swing animation they confirm.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class Abilities
    {
        /// <summary>
        /// Builds the CasterInfoReply for an ability an item gives (a tool's swing, a consumable's use): the item's name and
        /// description, the tool range, and flags that let the client switch tool mode and skip resource costs (no
        /// resource pools are sent yet).
        /// </summary>
        public static AbilityCasterInfoReply BuildItemAbilityInfo(ItemDefinitionManager.ItemDefinition item,
            ItemDefinitionManager.ItemAbility ability)
        {
            var reply = new AbilityCasterInfoReply
            {
                AbilityId = ability.AbilityId,
                NameId = item.NameId,
                DescriptionId = item.DescriptionId,
                // Lets the client re-pick its tool mode (mining for a pick) now that it knows the ability.
                UpdatesToolMode = true,
                MaxRange = ToolRange,
                // No resource pools are sent yet, so the ability must not require one.
                IgnoreCostPool = true,
                Ua0 = ability.AbilityId,
                AnimationId = 245,
                // About one swing a second, so holding the button doesn't flood the server with casts.
                CastTime = 0.75f,
                RecoveryTime = 0.25f,
                Bc4 = true,
                // The ability's own cooldown (struct +0x70 → record +0x14c, FUN_142d79400): potions.
                U70 = Consumables.CooldownOf(ability.AbilityId)
            };
            if (IsHarvestAbility(ability.AbilityId))
            {
                reply.MaxRange = BaseToolReach;
                // Harvest tools repeat while the button is held, so they must not start a global cooldown: any cast or
                // recovery time lands in it (+0x9c/+0xa0 → player +0x75620) and every held retry or quick click then
                // fails with "ability on cooldown" (tried a 1 s cast time 2026-10-11: one swing, then only cooldowns).
                // The pace is kept server-side instead (TooSoon), and the swing animation is sent by the server
                // (Emotes.ShowSwing to the swinger too). U68 set: recast = 50 / stat 13 + base (FUN_142d77f20).
                reply.CastTime = 0f;
                reply.RecoveryTime = 0f;
                reply.U68 = 1;
                // Ua0 lands in the ability's cost-resource id (+0x7c). The held-button repeat (ActionStateMining update
                // FUN_143677b40 → ClientActionManager +0x28 → FUN_142d80f30) only fires again while the player can
                // afford the cost in that resource; naming a resource that doesn't exist (the ability id) stopped it
                // after the first swing.
                reply.Ua0 = 0;
            }
            // An axe (and the chop of the Pickaxes and the NovaTech tools) targets trees only: the client checks this rule
            // before it outlines, shows the axe cursor or swings (FUN_143730e50). Trees carry their profile for it
            // (Gathering.SetLife). The ability record is cached per session, so a change reaches a client at its next login.
            if (LoggingAbilities.Contains(ability.AbilityId) || ability.AbilityId == ExtractorChop)
                reply.U90 = TreeTargetRequirement;
            if (ReapingAbilities.Contains(ability.AbilityId))
            {
                // A held sickle draws its plant-harvest wedge (ActionStateReaping → PlantHarvestDecal) from this
                // ability's arc: ArcDegrees is the angle, MinRange/MaxRange the inner/outer reach in metres
                // (FUN_1433abd90 → reaping SetParam 9/10/11). With no angle the wedge has no width and isn't seen.
                reply.ArcDegrees = SickleArcDegrees;
                reply.MinRange = 0f;
                reply.MaxRange = SickleReach;
            }
            return reply;
        }

        /// <summary>
        /// Answers a cast: AbilityCastSuccess now, then AbilityEnd once the cast time is over. The end clears the
        /// client's current ability (FUN_142d798a0 → +0x2ac) and its pending cast; without it the client never casts
        /// again while the button is held (holding a pick or axe swung once).
        /// </summary>
        /// <summary>
        /// The swing animation a harvest cast confirms (CastSuccess +0x3c → FUN_142d5dfa0 → FUN_143cd5e90 plays an
        /// animation selection on the caster: the same ids PlayAnim uses, mining 226, logging 254, reaping 256; 245, the
        /// CasterInfo AnimationId, played nothing). It animates the player's own character without turning it, unlike a
        /// PlayAnim with a facing point (which pulled the moving player and camera towards each swing).
        /// </summary>
        private static uint SwingAnimation(uint ability)
            => LoggingAbilities.Contains(ability) ? 254u : ReapingAbilities.Contains(ability) ? 256u : 226u;

        /// <summary>Ends a charged cast: one CastSuccess carrying the attack's Release (the strike), or none.</summary>
        public static void AnswerCharged(Player session, AbilityCastAttempt attempt, uint release)
        {
            session.Send(new AbilityCastSuccess
            {
                CasterGuid = session.PlayerGuid,
                CastGuid = attempt.CastGuid,
                CastHash = attempt.CastHash,
                AbilityId = attempt.AbilityId,
                AnimationId = release
            });
        }

        /// <summary>
        /// A refused cast (not enough Energy, no item that gives the ability, a consumable that can't be used now):
        /// CastFail, the client's own answer for it (see <see cref="AbilityCastFail"/>) — it ends the cast and gives the
        /// hotbar slot its cooldown back.
        /// </summary>
        public static void Refuse(Player session, AbilityCastAttempt attempt)
        {
            log.Info($"{session.CharacterName}: cast {attempt.AbilityId} refused (CastFail).");
            session.Send(new AbilityCastFail
            {
                CasterGuid = session.PlayerGuid,
                CastGuid = attempt.CastGuid,
                CastHash = attempt.CastHash,
                AbilityId = attempt.AbilityId
            });
        }

        public static void Answer(Player session, AbilityCastAttempt attempt, bool swung = false,
            WeaponAttacks.Animation? animation = null)
        {
            session.Send(new AbilityCastSuccess
            {
                CasterGuid = session.PlayerGuid,
                CastGuid = attempt.CastGuid,
                CastHash = attempt.CastHash,
                AbilityId = attempt.AbilityId,
                AnimationId = animation?.Enter ?? (swung ? SwingAnimation(attempt.AbilityId) : 0)
            });
            ulong caster = session.PlayerGuid, castGuid = attempt.CastGuid;
            uint castHash = attempt.CastHash, ability = attempt.AbilityId;
            // A weapon attack's Enter is followed by its Release (the strike) on the caster's own client too. Not as a
            // second "own cast" success: with Force (+0x48) the client's own-cast branch (FUN_142d7a370) played
            // ActiveTimeStart 509 again and scheduled another ActiveTimeEnd 510, whose STOPS_CURRENT_SELECTION cut the
            // strike short (measured 2026-10-14, re/test/scenarios/adhoc/castanim). Without it only the selection plays.
            if (animation is { Release: not 0 } weaponSwing)
                GameClock.Delay(weaponSwing.ReleaseMs).ContinueWith(_ =>
                {
                    if (!session.Disconnected)
                        session.Send(new AbilityCastSuccess
                        {
                            CasterGuid = caster, CastGuid = castGuid, CastHash = castHash, AbilityId = ability,
                            AnimationId = weaponSwing.Release, Force = false
                        });
                });
            // The swing is an Enter/Release pair (MODLOG: pick 226/227, axe 254/255, sickle 256/257); the confirm
            // carries the Enter, a second confirm 350 ms later the Release (without it the character froze in the
            // wind-up until the next swing).
            if (swung)
                GameClock.Delay(350).ContinueWith(_ =>
                {
                    if (!session.Disconnected)
                        session.Send(new AbilityCastSuccess
                        {
                            CasterGuid = caster, CastGuid = castGuid, CastHash = castHash, AbilityId = ability,
                            AnimationId = SwingAnimation(ability) + 1
                        });
                });
            GameClock.Delay(AbilityEndDelay).ContinueWith(_ =>
            {
                if (!session.Disconnected)
                    SendAbilityEnd(session, castGuid, castHash, ability);
            });
        }

        /// <summary>
        /// AbilityEnd (<see cref="AbilityAbilityEnd"/>, Abilities 0x27 sub 5): the caster's client clears its current
        /// ability when it is this one.
        /// </summary>
        public static void SendAbilityEnd(Player session, ulong castGuid, uint castHash, uint ability)
        {
            session.Send(new AbilityAbilityEnd { CastGuid = castGuid, CastHash = castHash, AbilityId = ability, Caster = session.PlayerGuid });
        }

        /// <summary>RequirementExpressions 20 "Target is Harvestable Tree" (TargetIsProfile 200-214) [P data; I that live used it].</summary>
        public const uint TreeTargetRequirement = 20;

        /// <summary>The NovaTech Extractor / Holoseeker's chop (its logging-slot ability; 1036 is its dig).</summary>
        private const uint ExtractorChop = 1037;
    }
}

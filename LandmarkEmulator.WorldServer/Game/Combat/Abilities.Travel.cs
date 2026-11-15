// Abilities.Travel.cs: part of the partial class Abilities (main file: Abilities.cs).
//
// The travel abilities: Travel to Spire, to My Site and to a friend, their cooldowns and the cooldown text, and the
// arrival beside a friend.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class Abilities
    {
        /// <summary>
        /// Travel window casts. Answers the cast, then, once the 4-second cast animation is over (the client ignores a
        /// teleport while it plays), moves the player: 186 "My Sites" to their build site, 185 "Spire" to the Spire.
        /// The cast only carries the caster's own position, so the destination is decided here.
        /// </summary>
        private static void Travel(Player session, AbilityCastAttempt attempt)
        {
            if (TravelCooldownLeft(session, attempt.AbilityId) is TimeSpan travelLeft)
            {
                // Spire / My Site on cooldown (owner setting TravelCooldownSeconds, off as live 2016): as for 187 below.
                Refuse(session, attempt);
                string format = Shared.GameTable.Text.TextManager.Instance.GetTextForId(FriendTeleportCooldownText)
                    ?? "This ability is on cooldown for another %d minutes and %d seconds.";
                Chat.System(session, ReplaceFirst(ReplaceFirst(format, "%d", ((int)travelLeft.TotalMinutes).ToString()), "%d", travelLeft.Seconds.ToString()));
                return;
            }
            // The Spire / My Site cooldown starts below, where the trip is actually scheduled (a My Site cast with no site
            // used to start it too; trace/0695/phaseE4-logic.md F9).
            if (attempt.AbilityId == 187 && FriendTeleportCooldownLeft(session) is TimeSpan left)
            {
                // On cooldown (owner setting, off as live): CastFail ends the cast and gives the slot back.
                Refuse(session, attempt);
                string format = Shared.GameTable.Text.TextManager.Instance.GetTextForId(FriendTeleportCooldownText)
                    ?? "This ability is on cooldown for another %d minutes and %d seconds.";
                Chat.System(session, ReplaceFirst(ReplaceFirst(format, "%d", ((int)left.TotalMinutes).ToString()), "%d", left.Seconds.ToString()));
                return;
            }
            Answer(session, attempt);
            // The cast carries the caster's own position, not the destination (no destination packet is sent):
            // 186 from "My Sites" goes to the player's build site.
            if (attempt.AbilityId == 186 && Claims.ArrivalOf(session.PlayerGuid) is (System.Numerics.Vector3 site, uint siteZone, ulong siteId))
            {
                var ground = TerrainHeights.OnGround(site.X, site.Z, siteZone) ?? site;
                StoryTools.ExpectArrival(session, siteId, respawn: false);
                // The client ignores a teleport while its travel cast is still playing, so wait for it to end.
                Later(TravelCastTime, () =>
                {
                    if (!session.Disconnected)
                        Teleport.ToZone(session, ground + new System.Numerics.Vector3(0, 1, 0), siteZone, Claims.ArrivalFacingOf(session.PlayerGuid));
                });
                StartTravelCooldown(session, attempt.AbilityId);
                log.Info($"{session.CharacterName} travels to their build site {ground}.");
                return;
            }
            if (attempt.AbilityId == 187)
            {
                // Travel to a friend (StringHashToValue Teleport.FriendAbilityId = 187; the client's Lua TeleportToFriend
                // casts it at the friend). The friend's guid should be the cast's target; failing that, any online
                // player's guid found in the cast tail.
                ulong friendGuid = TargetGuid(attempt, session);
                Player friend = PlayerManager.FindByGuid(friendGuid) ?? FindPlayerIn(attempt.Tail, session);
                if (friend == null && friendGuid != 0 && friendGuid != session.PlayerGuid)
                {
                    // Not on this world: ask the social service where they are (its presence lookup waits up to a second,
                    // so off the tick), then travel to their world beside them (TASKS E.13, features audit #63).
                    System.Threading.Tasks.Task.Run(() =>
                    {
                        Social.SocialPresence where = Social.SocialServices.Presence.Find(friendGuid);
                        // Offline: the client's own "[player] is not online at this." with the friend's name (L175; the
                        // name lookup stays off the world thread).
                        string offline = where == null ? TargetNotOnline.NameOf(friendGuid) : null;
                        // The travel itself on the world thread (Later), as every other travel cast's.
                        Later(TravelCastTime, () =>
                        {
                            if (session.Disconnected)
                                return;
                            if (where == null)
                            {
                                if (offline == null || !TargetNotOnline.Tell(session, friendGuid, offline))
                                    Chat.System(session, "Your friend isn't online.");
                            }
                            else if (!CrossWorld.TravelToFriend(session, where.WorldId, where.ZoneId, friendGuid))
                                Chat.System(session, "Your friend is on a world you can't travel to from here.");
                            else
                            {
                                StartFriendTeleportCooldown(session);
                                log.Info($"{session.CharacterName} travels to {where.Name} on world {where.WorldId}.");
                            }
                        });
                    });
                    return;
                }
                if (friend == null || friend == session)
                {
                    Chat.System(session, "Your friend isn't online.");
                    return;
                }
                Later(TravelCastTime, () =>
                {
                    if (session.Disconnected || friend.Disconnected)
                        return;
                    // Beside the friend, never below the ground there (a stale or underground friend position would
                    // otherwise leave the traveller under the terrain).
                    var at = friend.Position + new System.Numerics.Vector3(1.5f, 0f, 1.5f);
                    if (TerrainHeights.HeightAt(at.X, at.Z, friend.ZoneId) is float ground && ground > at.Y)
                        at.Y = ground;
                    Teleport.ToZone(session, at + new System.Numerics.Vector3(0f, 1f, 0f), friend.ZoneId);
                });
                StartFriendTeleportCooldown(session);
                log.Info($"{session.CharacterName} travels to {friend.CharacterName}.");
                return;
            }
            if (attempt.AbilityId == 185)
            {
                Later(TravelCastTime, () =>
                {
                    if (!session.Disconnected)
                        Spire.TravelTo(session);
                });
                StartTravelCooldown(session, attempt.AbilityId);
                return;
            }
            log.Debug($"{session.CharacterName} travel cast {attempt.AbilityId} has no destination yet.");
        }

        /// <summary>
        /// Teleport to Friend's cooldown (trace/0695/audit-wiki-gaps.md #15). Live's history [P developer notes]: 2 May
        /// 2014: the friend teleport keeps its 30 minute cooldown (design/forum/patches/2014-05-02-34889); 17 Sep 2014:
        /// it shows an error while on cooldown (2014-09-16-48275); 5 May 2015 (the big wipe): the cooldown for
        /// teleporting to a friend from the contact list is gone (2015-05-05-54485), and no later note brings it back.
        /// So the 2016 game had none: the setting
        /// FriendTeleportCooldownSeconds (Docker FRIEND_TELEPORT_COOLDOWN_SECONDS) is 0 by default; 1800 = the 2014 alpha's
        /// 30 minutes. The wiki's "cool down period" (Chests page) describes the 2014 game.
        /// <para>
        /// The client refuses by itself [P, 0.695]: Lua Ui.TeleportToFriend (FUN_1435c91f0) reads Teleport.FriendAbilityId
        /// (StringHashToValue 0xD84CF278 = 187) and computes cooldown − elapsed: the cooldown is the ability record's +0x14c
        /// seconds (FUN_142e173d0; less the entity's +0x4a74 share when record +0x150 is set), the elapsed time the player's
        /// timer keyed by record +0x7c (FUN_142e16440 → FUN_142fcd170, player +0x75420; a timer never started counts as
        /// the full cooldown). Above 0 it shows AbilityCastError.OnCooldown = 562080 "This ability is on cooldown for
        /// another %d minutes and %d seconds." itself (FUN_142b24220 with secs / 60, secs % 60) and does not cast.
        /// The record comes from 187's caster info (store FUN_142e187a0: reply +0x70 → record +0x14c, +0xa0 → +0x7c,
        /// bool +0xa4 → +0x80, bool +0xca → +0x150), and the timer starts when a CastSuccess for the player's own cast
        /// arrives while record +0x80 is set (FUN_142e18340 → FUN_142fd1cb0). So the cooldown goes into 187's caster info
        /// (CasterInfo.CapturedCasterInfo: +0x70 = <see cref="FriendTeleportCooldownSeconds"/>; the body's +0xa0 = 187 and
        /// +0xa4 = 1 already). Before L182 it carried the 1098 capture's 60 s, a client-side cooldown live 2016 did not
        /// have. The server keeps its own check as the fallback: CastFail (the client ends the cast and hands the slot
        /// back) and the same text as a system line. Stat 53 cStatTeleportCooldown has no client reader [P negative,
        /// agent-leadsC.md L182]. Per character, kept in memory (a restart clears it).
        /// </para>
        /// </summary>
        private const uint FriendTeleportCooldownText = 562080;

        /// <summary>Travel to a friend: StringHashToValue Teleport.FriendAbilityId (0xD84CF278).</summary>
        public const uint FriendTeleportAbility = 187;

        /// <summary>The setting FriendTeleportCooldownSeconds (0 = none, live 2016); also sent in 187's caster info (+0x70).</summary>
        public static int FriendTeleportCooldownSeconds => Math.Max(0,
            WorldConfig.Current?.FriendTeleportCooldownSeconds ?? 0);

        private static TimeSpan FriendTeleportCooldown => TimeSpan.FromSeconds(FriendTeleportCooldownSeconds);

        /// <summary>Time left on the player's Teleport to Friend cooldown; null when they may teleport.</summary>
        private static TimeSpan? FriendTeleportCooldownLeft(Player session)
        {
            TimeSpan cooldown = FriendTeleportCooldown;
            if (cooldown <= TimeSpan.Zero || !friendTeleportUsed.TryGetValue(session.PlayerGuid, out DateTime used))
                return null;
            TimeSpan left = used + cooldown - GameClock.UtcNow;
            return left > TimeSpan.Zero ? left : null;
        }

        private static void StartFriendTeleportCooldown(Player session)
        {
            if (FriendTeleportCooldown > TimeSpan.Zero)
                friendTeleportUsed[session.PlayerGuid] = GameClock.UtcNow;
        }

        /// <summary>
        /// Travel to Spire (185) and Travel to My Site (186): their cooldown (OPEN-LEADS L188). Live's history [P developer
        /// notes]: 26 Mar 2014 the claim and Spire teleports had separate one-hour cooldowns
        /// (design/forum/patches/2014-03-26-26040); 1 May 2014 the own-claim teleport went to 30 minutes (2014-05-01-34656);
        /// 2 May 2014 "adjusted the cooldowns on teleports" (2014-05-02-34889); 17 Dec 2014 the Stone of Recall (to your
        /// claim or the surface Spire) and the Portal Shard (Spire, 10 minutes) (2014-12-15-51046); <b>5 May 2015 "The
        /// Stone of Recall no longer has a cooldown"</b> (2015-05-05-54485, with the friend and gallery teleports); 21 Mar
        /// 2016 the Teleport menu (these two abilities) "replaces the need for the Stone of Recall" (2016-03-21-56259). No
        /// later note, wiki page (Spire: "At any time, players can also use a UI element to travel") or 2016 forum post names
        /// a travel cooldown, and the 0.695 travel windows (re/as3_695 TeleportWidget / TeleportSpireWidget) show none. So
        /// 2016 had none [I strong]: the setting TravelCooldownSeconds (Docker TRAVEL_COOLDOWN_SECONDS) is 0 by default.
        /// <para>
        /// The 60 s the two casts carried before came from the Cozy Campfire's caster info (ability 1098, the capture the
        /// travel bodies were copied from: CasterInfo.CapturedCasterInfo), not from any travel data [P]. The client
        /// enforces whatever +0x70 says by itself (record +0x14c on the cast's cooldown group, started by its CastSuccess;
        /// see <see cref="FriendTeleportCooldownSeconds"/>), so the setting goes there too and the server checks it as the
        /// fallback with the same text 562080.
        /// </para>
        /// </summary>
        public static int TravelCooldownSeconds => Math.Max(0,
            WorldConfig.Current?.TravelCooldownSeconds ?? 0);

        /// <summary>The casts <see cref="TravelCooldownSeconds"/> covers: Travel to Spire 185, Travel to My Site 186.</summary>
        public static bool HasTravelCooldown(uint ability) => ability is 185 or 186;

        /// <summary>Time left on the player's Spire / My Site cooldown for this cast; null when they may travel.</summary>
        private static TimeSpan? TravelCooldownLeft(Player session, uint ability)
        {
            int seconds = TravelCooldownSeconds;
            if (seconds <= 0 || !HasTravelCooldown(ability) || !travelUsed.TryGetValue((session.PlayerGuid, ability), out DateTime used))
                return null;
            TimeSpan left = used + TimeSpan.FromSeconds(seconds) - GameClock.UtcNow;
            return left > TimeSpan.Zero ? left : null;
        }

        private static void StartTravelCooldown(Player session, uint ability)
        {
            if (TravelCooldownSeconds > 0 && HasTravelCooldown(ability))
                travelUsed[(session.PlayerGuid, ability)] = GameClock.UtcNow;
        }

        private static string ReplaceFirst(string text, string what, string with)
        {
            int at = text.IndexOf(what, StringComparison.Ordinal);
            return at < 0 ? text : text.Substring(0, at) + with + text.Substring(at + what.Length);
        }

        /// <summary>The first online player (other than the caster) whose guid appears anywhere in a cast's tail.</summary>
        /// <summary>
        /// The arrival of Travel to Friend from another world (WorldSession's transfer re-zone, TASKS E.13): beside the
        /// friend if they are on this world, as the same-world travel places them. False when they aren't here (the
        /// traveller then gets the landscape's usual arrival).
        /// </summary>
        public static bool ArriveBesideFriend(Player session, ulong friendGuid)
        {
            if (PlayerManager.FindByGuid(friendGuid) is not Player friend || friend.Disconnected)
                return false;
            var at = friend.Position + new System.Numerics.Vector3(1.5f, 0f, 1.5f);
            if (TerrainHeights.HeightAt(at.X, at.Z, friend.ZoneId) is float ground && ground > at.Y)
                at.Y = ground;
            Teleport.ToZone(session, at + new System.Numerics.Vector3(0f, 1f, 0f), friend.ZoneId);
            log.Info($"{session.CharacterName} arrives from another world beside {friend.CharacterName}.");
            return true;
        }

        private static Player FindPlayerIn(byte[] tail, Player caster)
        {
            if (tail == null)
                return null;
            for (int i = 0; i + 8 <= tail.Length; i++)
            {
                ulong value = BitConverter.ToUInt64(tail, i);
                if (value != 0 && value != caster.PlayerGuid && PlayerManager.FindByGuid(value) is Player found)
                    return found;
            }
            return null;
        }
    }
}

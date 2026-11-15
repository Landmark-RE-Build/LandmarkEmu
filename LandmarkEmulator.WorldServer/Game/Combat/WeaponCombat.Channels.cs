// WeaponCombat.Channels.cs: part of the partial class WeaponCombat (main file: WeaponCombat.cs).
//
// Held channels (Unload, Torrent, Dark Embrace, Consecrate, the Recon volley, the blocking stances): opening one,
// confirming it with CastContinue, the release and the server's own end, and channels nobody ended.

namespace LandmarkEmulator.WorldServer.Game.Combat
{
    public static partial class WeaponCombat
    {
        // ---- Held channels (Unload, Torrent, Dark Embrace, Consecrate, the Recon volley, the blocking stances) ----------
        //
        // The client's side [P, 0.695]: the caster info's channelled kind (MovementEffects.ChannelledKind 0x216b5dcb) makes
        // the cast start (FUN_142e0f810) set the cast mode +0x2b0 = 2 and the input manager (UpdateCastState
        // FUN_1434793b0) its state 3; while the button stays down nothing is needed from the server (CastContinue,
        // FUN_142e17b90, confirms without resetting the cast; a CastSuccess would end it). When the button comes up,
        // GiveTime (FUN_1434783f0, "GiveTime: Channel: end ability") calls CancelCast FUN_142e0f5a0(manager, 0), which sends
        // CancelCast 0x27/0x0F {bool 0}. A weapon channel runs no client-executed effect (+0x2b8 empty), so that CancelCast
        // leaves the current ability (+0x2a0) set and the client refuses every cast until the server answers: the release
        // is answered at once with CastSuccess (Force off: it acts only while the ability is still the current one) and
        // AbilityEnd. Ending it from the server (last hit, out of Energy, death, the block used up) is the same answer;
        // the client's input manager then finds the cast mode back at 0 and sends nothing more.
        // 11 May 2016 hotfix notes (P5273): "Secondary channeled abilities should now show a cast bar" — the right mouse's
        // channels were channelled casts on live [P]. The number of hits (Attack.Ticks) and the stance's length
        // (Status.Block) are ours and act as the channel's longest hold [I].

        private sealed class WeaponChannel
        {
            public AbilityCastAttempt Cast;
            public Swing Swing;
            public bool Block;
            public DateTime Started;
            public int LongestMs;
        }

        /// <summary>Is this cast id a held channel of this weapon (the channelled kind in its caster info)?</summary>
        public static bool IsChannel(ItemDefinitionManager.ItemDefinition weapon, uint ability)
            => AttackOf(weapon, ability)?.Channel == true;

        private static void OpenChannel(Player p, AbilityCastAttempt cast, Swing swing, bool block)
        {
            Attack a = swing.Attack;
            int longest = block ? (int)(Statuses.Defs[Status.Block].Seconds * 1000) : a.TickMs * Math.Max(1, a.Ticks);
            WeaponChannel old;
            lock (sync)
            {
                channels.Remove(p, out old);
                channels[p] = new WeaponChannel { Cast = cast, Swing = swing, Block = block, Started = GameClock.UtcNow, LongestMs = longest };
            }
            // An older channel still on record (its CancelCast lost): the client replaced it with this cast.
            if (old != null)
                old.Swing.Stopped = true;
            log.Debug($"{p.CharacterName} channels {cast.AbilityId}{(block ? " (stance)" : "")}.");
        }

        /// <summary>
        /// Is this cast still an open held channel? Then the cast's handler confirms it (<see cref="ContinueChannel"/>)
        /// instead of answering: an answer would end the client's channel. Must check the live channel only — a released
        /// stance that left its cast guid remembered made the next cast with the same guid (Flame Bound Bastion after
        /// Molten Rebuke) skip CastSuccess and lock the client until relog (2026-10-27).
        /// </summary>
        public static bool ChannelOpened(Player p, AbilityCastAttempt cast)
        {
            lock (sync)
                return channels.TryGetValue(p, out WeaponChannel c)
                    && c.Cast.CastGuid == cast.CastGuid
                    && c.Cast.CastHash == cast.CastHash;
        }

        /// <summary>
        /// Confirms a held channel to the caster's client: CastContinue (it never resets the cast) carrying the attack's
        /// Enter selection, then its Release after the attack time, as the two CastSuccess of an instant attack do
        /// (Abilities.Answer). Nothing goes out once the channel has ended.
        /// </summary>
        public static void ContinueChannel(Player p, AbilityCastAttempt cast, WeaponAttacks.Animation? animation)
        {
            if (!ChannelStillOpen(p, cast))
                return;
            p.Send(Continue(p, cast, animation?.Enter ?? 0));
            if (animation is { Release: not 0 } a)
                Later(a.ReleaseMs, () =>
                {
                    if (!p.Disconnected && ChannelStillOpen(p, cast))
                        p.Send(Continue(p, cast, a.Release));
                });
        }

        private static bool ChannelStillOpen(Player p, AbilityCastAttempt cast)
        {
            lock (sync)
                return channels.TryGetValue(p, out WeaponChannel c) && c.Cast.CastGuid == cast.CastGuid;
        }

        private static AbilityCastContinue Continue(Player p, AbilityCastAttempt cast, uint animation) => new()
        {
            CasterGuid = p.PlayerGuid,
            CastGuid = cast.CastGuid,
            CastHash = cast.CastHash,
            AbilityId = cast.AbilityId,
            AnimationId = animation
        };

        /// <summary>
        /// CancelCast with a weapon channel open: the button was let go (or another input interrupted it). The remaining
        /// hits are dropped, a stance comes down, and the cast is answered now. False when no channel was open.
        /// </summary>
        public static bool ReleaseChannel(Player p)
        {
            WeaponChannel c;
            lock (sync)
                if (!channels.Remove(p, out c))
                    return false;
            c.Swing.Stopped = true;
            if (c.Block)
                Statuses.Remove(p.PlayerGuid, Status.Block);
            AnswerChannel(p, c.Cast);
            log.Info($"{p.CharacterName} channel {c.Cast.AbilityId} released after {(DateTime.UtcNow - c.Started).TotalSeconds:0.00} s.");
            return true;
        }

        /// <summary>The server ends a player's channel (only the one this swing belongs to): the cast's answer.</summary>
        private static void EndChannel(Player p, Swing swing, string why)
        {
            WeaponChannel c;
            lock (sync)
            {
                if (!channels.TryGetValue(p, out c) || !ReferenceEquals(c.Swing, swing))
                    return;
                channels.Remove(p);
            }
            swing.Stopped = true;
            if (!p.Disconnected)
                AnswerChannel(p, c.Cast);
            log.Info($"{p.CharacterName} channel {c.Cast.AbilityId} ended: {why}.");
        }

        /// <summary>A blocking stance came down on its own (it caught a hit, it ran out, death): its channel ends.</summary>
        private static void StanceEnded(Player p)
        {
            Swing swing;
            lock (sync)
                swing = channels.TryGetValue(p, out WeaponChannel c) && c.Block ? c.Swing : null;
            if (swing != null)
                EndChannel(p, swing, "the stance came down");
        }

        /// <summary>
        /// A channel's final answer: CastSuccess with Force off (ends the client's channel and its casting state only while
        /// the ability is still its current cast, FUN_142e18340), then AbilityEnd — as MovementEffects ends Shift's sprint.
        /// </summary>
        private static void AnswerChannel(Player p, AbilityCastAttempt cast)
        {
            p.Send(new AbilityCastSuccess
            {
                CasterGuid = p.PlayerGuid,
                CastGuid = cast.CastGuid,
                CastHash = cast.CastHash,
                AbilityId = cast.AbilityId,
                Force = false
            });
            Abilities.SendAbilityEnd(p, cast.CastGuid, cast.CastHash, cast.AbilityId);
        }

        /// <summary>A channel nobody ended (a lost CancelCast, a rule that threw): ended 3 s after its longest hold.</summary>
        private static void ExpireChannels(DateTime now)
        {
            List<(Player P, Swing S)> stale;
            lock (sync)
                stale = channels.Where(c => (now - c.Value.Started).TotalMilliseconds > c.Value.LongestMs + 3000)
                    .Select(c => (c.Key, c.Value.Swing)).ToList();
            foreach (var (p, swing) in stale)
                EndChannel(p, swing, "expired");
        }
    }
}

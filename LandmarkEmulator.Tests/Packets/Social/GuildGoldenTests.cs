// GuildGoldenTests.cs: the goldens of Guild 0x83 (u16 sub), recorded on the code before the family got its new-form
// models (rewrite Phase 4 lane L1b, commit A of the per-family recipe, docs/packets/recipe.md): the world's guilds (the
// in-process social service) and the social service's (SocialServer/GuildService), driven by one script.

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Guild 0x83 in its two places, one request script for both.
    /// <list type="bullet">
    /// <item><c>World-Session.txt</c>: the world's guilds (Game/Social/Guilds*.cs) for three players on one landscape, every
    /// request fed through the receive path: create (bad names, taken, already in a guild), invitations (by name, by guid,
    /// accept, decline, revoke, unknown and repeated), the MOTD, description and app data, rank edits, rank changes (the
    /// leadership transfer too), guild chat mutes, kicks, quitting, a relog and disbanding; each step, then what each
    /// player was sent.</item>
    /// <item><c>World-Malformed.txt</c>: empty, short and unreadable bodies of every sub and unknown subs, from a guild
    /// leader (so every reader is reached).</item>
    /// <item><c>Social-Session.txt</c>: the same script on the social service (SocialServer/GuildService.cs) on a loopback
    /// port, three characters on one world link, each request handed on as a world does (ClientRequestForward); each
    /// step, then what each connection got. The service stamps times with the real clock: every 8-byte value and every
    /// decimal text of a second within the test's run reads as <c>EE…</c> / <c>#…</c>.</item>
    /// </list>
    /// </summary>
    public sealed class GuildGoldenTests
    {
        private const uint Zone = 915;   // a landscape no other test uses

        /// <summary>One request of the script: who sends it (0, 1, 2), the u16 sub and the body after it.</summary>
        private delegate void Request(string label, int who, ushort sub, byte[] body);

        // ------------------------------------------------------------------------------------------------ the world

        [Fact]
        public void World_Session_MatchesTheGolden()
        {
            string text = RunWorld(new[] { (0x7D80_8301ul, "Founder"), (0x7D80_8302ul, "Recruit"), (0x7D80_8303ul, "Drifter") },
                (step, relog, guids) => Script(step, relog, guids));
            Golden.MatchText("Packets/Guild/World-Session", text,
                "The world's guilds for three players (A Founder, B Recruit, C Drifter): each request, then the packets each "
                + "player was sent (GuildGoldenTests).");
        }

        [Fact]
        public void World_Malformed_MatchesTheGolden()
        {
            string text = RunWorld(new[] { (0x7D80_8311ul, "Keeper"), (0x7D80_8312ul, "Visitor"), (0x7D80_8313ul, "Bystander") },
                (step, _, _) => Malformed(step));
            Golden.MatchText("Packets/Guild/World-Malformed", text,
                "The world's guilds: empty, short and unreadable bodies of every sub and unknown subs, from a guild leader "
                + "(GuildGoldenTests).");
        }

        private static string RunWorld((ulong Guid, string Name)[] characters,
            Action<Request, Action<string, int>, ulong[]> script)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            var players = characters.Select((c, i) => ($"{(char)('A' + i)}", Session(world, c.Guid, c.Name))).ToList();
            var log = new StringBuilder();
            // The guild list loads from the (empty) database on first use and is not part of the test reset (it is a table
            // loaded from the database): start from an unloaded list and put the previous one back afterwards.
            object guildsBefore = Guilds.GuildsForTests;
            Guilds.GuildsForTests = null;
            try
            {
                foreach ((_, WorldSession s) in players)
                    Guilds.Enter(s.Player);
                Collect(log, "entry", players);
                void Step(string label, int who, ushort sub, byte[] body)
                {
                    world.Advance(1000);
                    FakeWorld.FeedUnchecked(players[who].Item2, ZoneWire.Of(ZoneMessageOpcode.GuildBase,
                        Wire.Write(w => { w.WriteUShort(sub); w.WriteBytes(body); })));
                    Collect(log, label, players);
                }
                void Relog(string label, int who)
                {
                    Guilds.Leave(players[who].Item2.Player);
                    Collect(log, $"{label}: leave", players);
                    Guilds.Enter(players[who].Item2.Player);
                    Collect(log, $"{label}: enter", players);
                }
                script(Step, Relog, characters.Select(c => c.Guid).ToArray());
                return log.ToString();
            }
            finally
            {
                Guilds.GuildsForTests = guildsBefore;
                foreach ((_, WorldSession s) in players)
                    PlayerManager.PlayersForTests.Remove(s.Player);
            }
        }

        // ------------------------------------------------------------------------------------------------ the social service

        [Fact]
        public void SocialService_Session_MatchesTheGolden()
        {
            const ulong Founder = 0x7D80_8321, Recruit = 0x7D80_8322, Drifter = 0x7D80_8323;
            var store = new MemorySocialStore();
            store.UpsertCharacter(Founder, 40, "Founder");
            store.UpsertCharacter(Recruit, 41, "Recruit");
            store.UpsertCharacter(Drifter, 42, "Drifter");
            long from = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            using var social = new ChatGoldenTests.SocialEnd(store, (Founder, "Founder"), (Recruit, "Recruit"), (Drifter, "Drifter"));
            var log = new StringBuilder();
            string[] labels = { "M", "L", "T" };
            void Drain(string label)
            {
                long to = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 1;
                foreach ((string who, byte[] packet) in social.Barrier())
                    log.AppendLine($"{label}: {who} {Convert.ToHexString(MaskTimes(packet, from, to))}");
                log.AppendLine($"{label}: done");
            }
            Drain("entry");
            void Step(string label, int who, ushort sub, byte[] body)
            {
                social.Forward(who, SocialMessages.GuildFamily, sub, body);
                Drain(label);
            }
            Script(Step, null, new[] { Founder, Recruit, Drifter });
            Golden.MatchText("Packets/Guild/Social-Session", log.ToString(),
                "The social service's guilds for three characters on one world link (M Founder, L Recruit, T Drifter): each "
                + "request, then the packets each connection got, up to the barrier's answer (GuildGoldenTests; times masked).");
        }

        // ------------------------------------------------------------------------------------------------ the scripts

        /// <summary>
        /// The guild script: 0 founds the guild, 1 joins, 2 declines, joins and is kicked; ranks, texts and mutes; 0 hands
        /// the leadership to 1, who disbands. <paramref name="relog"/> (the world only) logs a player out and in again.
        /// </summary>
        private static void Script(Request step, Action<string, int> relog, ulong[] guids)
        {
            const ulong Guild = 1;
            step("create, too short", 0, 1, Str("ab"));
            step("create, a bad letter", 0, 1, Str("Bad!Name"));
            step("create Stone Wardens (trimmed)", 0, 1, Str("  Stone Wardens "));
            step("create again, already in one", 0, 1, Str("Other Guild"));
            step("create, the name taken", 2, 1, Str("stone wardens"));
            step("invite by name", 0, 4, Invite(Guild, 0, " recruit "));
            step("invite again", 0, 4, Invite(Guild, 0, "Recruit"));
            step("invite nobody", 0, 4, Invite(Guild, 0, "Nobody"));
            step("invite by guid", 0, 4, Invite(Guild, guids[2], ""));
            step("invite from outside the guild", 1, 4, Invite(Guild, guids[2], ""));
            step("accept", 1, 5, Reply(1, true));
            step("decline", 2, 5, Reply(2, false));
            step("reply with no invitation", 2, 5, Reply(2, true));
            step("invite by guid again", 0, 4, Invite(Guild, guids[2], ""));
            step("revoke, not allowed", 1, 6, U64(3));
            step("revoke", 0, 6, U64(3));
            step("reply after the revoke", 2, 5, Reply(3, true));
            step("motd", 0, 0x0B, Wire.Write(w => { w.Write(Guild); w.Write("Welcome <font color=\"#ff0000\">all</font> [*player*]"); }));
            step("motd, not allowed", 1, 0x0B, Wire.Write(w => { w.Write(Guild); w.Write("mine now"); }));
            step("description", 0, 0x0F, Wire.Write(w => { w.Write(Guild); w.Write(""); w.Write(""); w.Write("A fine guild"); }));
            step("description, another guild", 0, 0x0F, Wire.Write(w => { w.Write(Guild + 5); w.Write("x"); w.Write(""); w.Write(""); }));
            step("app data", 0, 0x11, Wire.Write(w => { w.Write(Guild); w.Write("<GuildGameData GuildKeywords=\"SW\"/>"); }));
            step("app data, not GuildGameData", 0, 0x11, Wire.Write(w => { w.Write(Guild); w.Write("<Other/>"); }));
            step("rank added", 0, 0x0E, Rank(Guild, 2, " Veteran ", 0, 1, "ViewGuildLog", "UpdateMotd"));
            step("rank with extra entries", 0, 0x0E, Rank(Guild, 2, "Odd", 0, 1, extra: 1));
            step("rank removed (Member)", 0, 0x0E, Rank(Guild, 3, "Member", 2, 2));
            step("promote by name", 0, 0x0A, ChangeRank(Guild, guids[1], "Officer", "Player promoted from roster menu."));
            step("promote, unknown rank", 0, 0x0A, ChangeRank(Guild, guids[1], "", "no rank named"));
            step("change rank, not allowed", 1, 0x0A, ChangeRank(Guild, guids[0], "Member", ""));
            step("mute in guild chat", 0, 0x10, Mute(Guild, 5, 10, " recruit ", "Founder", true));
            step("unmute", 0, 0x10, Mute(Guild, 5, 0, "Recruit", "Founder", false));
            step("mute in officer chat, for good", 0, 0x10, Mute(Guild, 6, uint.MaxValue, "Recruit", "Founder", true));
            step("mute a stranger", 0, 0x10, Mute(Guild, 5, 1, "Nobody", "Founder", true));
            step("mute the leader", 1, 0x10, Mute(Guild, 5, 1, "Founder", "Recruit", true));
            step("mute, channel 9", 0, 0x10, Mute(Guild, 9, 1, "Recruit", "Founder", true));
            step("invite 2 once more", 0, 4, Invite(Guild, guids[2], ""));
            step("2 accepts", 2, 5, Reply(4, true));
            step("kick by name, not allowed", 2, 0x0C, Kick(Guild, 0, "Recruit"));
            step("kick by name", 0, 0x0C, Kick(Guild, 0, " drifter "));
            step("kick an unknown guid", 0, 0x0C, Kick(Guild, 0x7D80_83FF, ""));
            if (relog != null)
                relog("1 logs out and in", 1);
            step("quit, not in a guild", 2, 0x0D, U64(Guild));
            step("leadership to 1", 0, 0x0A, ChangeRank(Guild, guids[1], "Leader", "transfer"));
            step("disband, not the leader", 0, 2, Array.Empty<byte>());
            step("0 quits", 0, 0x0D, U64(Guild));
            step("1 disbands", 1, 2, Array.Empty<byte>());
            step("unknown sub 3 (rename)", 1, 3, Str("New Name"));
            step("unknown sub 7 (petition)", 1, 7, U64(Guild));
            step("create after the disband", 2, 1, Str("Stone Wardens"));
        }

        /// <summary>Every sub with empty, short and unreadable bodies, from the leader of a guild.</summary>
        private static void Malformed(Request step)
        {
            step("create Keepers", 0, 1, Str("Keepers"));
            byte[] ff = Enumerable.Repeat((byte)0xFF, 8).ToArray();
            for (ushort sub = 1; sub <= 0x12; sub++)
            {
                if (sub == 2 || sub == 0x0D)
                    continue;   // disband and quit read nothing: their empty body is the request
                step($"0x{sub:X2} empty", 0, sub, Array.Empty<byte>());
                step($"0x{sub:X2} short", 0, sub, new byte[] { 1, 0, 0 });
                step($"0x{sub:X2} ff64", 0, sub, ff);
            }
            step("invite, guid and no name", 0, 4, Wire.Write(w => { w.Write(1ul); w.Write(0ul); }));
            step("invite, a bad name length", 0, 4, Wire.Write(w => { w.Write(1ul); w.Write(0ul); w.Write(40u); w.Write((byte)'x'); }));
            step("kick, guid and no name", 0, 0x0C, Wire.Write(w => { w.Write(1ul); w.Write(0x7D80_8312ul); }));
            step("reply, 8 bytes", 1, 5, U64(1));
            step("rank, short permissions", 0, 0x0E, Wire.Write(w => { w.Write(1ul); w.Write(2u); w.Write("R"); w.Write(0u); w.Write(""); w.Write(0u); w.Write(3u); w.Write("A"); }));
            step("rank, a trailing byte", 0, 0x0E, Concat(Rank(1, 2, "Trail", 0, 1), new byte[] { 9 }));
            step("change rank, no trailing fields", 0, 0x0A, Wire.Write(w => { w.Write(1ul); w.Write(0x7D80_8312ul); w.Write(""); w.Write(0ul); w.Write("Officer"); w.Write(0u); w.Write("c"); }));
            step("mute, no flag", 0, 0x10, Wire.Write(w => { w.Write(1ul); w.Write(5u); w.Write(1u); w.Write("Visitor"); w.Write("Keeper"); }));
            step("motd, a trailing u64", 0, 0x0B, Wire.Write(w => { w.Write(1ul); w.Write("hello"); w.Write("by"); w.Write(7ul); }));
            step("create with trailing bytes", 1, 1, Concat(Str("Visitors"), new byte[] { 1, 2, 3 }));
            step("disband with a body", 1, 2, U64(2));
            step("quit with no body", 1, 0x0D, Array.Empty<byte>());
            step("unknown sub 0x1F", 0, 0x1F, ff);
            step("unknown sub 0xFFFF", 0, 0xFFFF, Array.Empty<byte>());
        }

        // ------------------------------------------------------------------------------------------------ bodies

        private static byte[] Str(string s) => Wire.Write(w => w.Write(s));
        private static byte[] U64(ulong v) => Wire.Write(w => w.Write(v));
        private static byte[] Concat(byte[] a, byte[] b) => a.Concat(b).ToArray();
        private static byte[] Invite(ulong guild, ulong invitee, string name)
            => Wire.Write(w => { w.Write(guild); w.Write(invitee); w.Write(name); });
        private static byte[] Kick(ulong guild, ulong member, string name)
            => Wire.Write(w => { w.Write(guild); w.Write(member); w.Write(name); });
        private static byte[] Reply(ulong invitation, bool accept) => Wire.Write(w => { w.Write(invitation); w.Write(accept); });

        /// <summary>GuildUpdateRankPacket as the client writes it (u64 guild, the rank, u32 action).</summary>
        private static byte[] Rank(ulong guild, uint level, string name, uint rankId, uint action, params string[] permissions)
            => Rank(guild, level, name, rankId, action, 0, permissions);

        private static byte[] Rank(ulong guild, uint level, string name, uint rankId, uint action, uint extra, params string[] permissions)
            => Wire.Write(w =>
            {
                w.Write(guild);
                w.Write(level);
                w.Write(name);
                w.Write(0u);
                w.Write("");
                w.Write(0u);
                w.Write((uint)permissions.Length);
                foreach (string p in permissions)
                    w.Write(p);
                w.Write(0u);
                w.Write(0u);
                w.Write(extra);
                w.Write("");
                w.Write(rankId);
                w.Write(action);
            });

        /// <summary>GuildChangeMemberRankPacket as the roster menu writes it.</summary>
        private static byte[] ChangeRank(ulong guild, ulong member, string rank, string comment) => Wire.Write(w =>
        {
            w.Write(guild);
            w.Write(member);
            w.Write("");
            w.Write(0ul);
            w.Write(rank);
            w.Write(0u);
            w.Write(comment);
            w.Write(false);
            w.Write(false);
            w.Write(0u);
        });

        private static byte[] Mute(ulong guild, uint channel, uint minutes, string member, string by, bool mute) => Wire.Write(w =>
        {
            w.Write(guild);
            w.Write(channel);
            w.Write(minutes);
            w.Write(member);
            w.Write(by);
            w.Write(mute);
        });

        // ------------------------------------------------------------------------------------------------ helpers

        private static WorldSession Session(FakeWorld world, ulong guid, string name)
        {
            WorldSession s = world.Session(guid, name, FakeWorld.Item(3253));
            s.CharacterForTests.ZoneId = Zone;
            s.Player.LoadingScreenDown = true;
            s.LastPositionForTests = new Vector3(0, 0, 0);
            PlayerManager.PlayersForTests.Add(s.Player);
            FakeWorld.Drain(s);
            return s;
        }

        private static void Collect(StringBuilder log, string label, List<(string Label, WorldSession Session)> players)
        {
            log.AppendLine($"{label}:");
            foreach ((string who, WorldSession s) in players)
                foreach (byte[] packet in FakeWorld.Drain(s))
                    log.AppendLine($"  {who} {Convert.ToHexString(packet)}");
        }

        /// <summary>
        /// The packet with the service's clock readings masked: every little-endian u64 and every decimal text whose value
        /// is a second in [<paramref name="from"/>, <paramref name="to"/>] (invitation and News times, a member's
        /// LastOnline) becomes 0xEE bytes / '#' characters of the same length.
        /// </summary>
        private static byte[] MaskTimes(byte[] packet, long from, long to)
        {
            byte[] masked = (byte[])packet.Clone();
            for (long t = from; t <= to; t++)
            {
                Replace(masked, BitConverter.GetBytes((ulong)t), 0xEE);
                Replace(masked, Encoding.ASCII.GetBytes(t.ToString()), (byte)'#');
            }
            return masked;
        }

        private static void Replace(byte[] data, byte[] pattern, byte with)
        {
            for (int at = data.AsSpan().IndexOf(pattern), start = 0; at >= 0; at = data.AsSpan(start).IndexOf(pattern))
            {
                at += start;
                Array.Fill(data, with, at, pattern.Length);
                start = at + pattern.Length;
                if (start >= data.Length)
                    break;
            }
        }
    }
}

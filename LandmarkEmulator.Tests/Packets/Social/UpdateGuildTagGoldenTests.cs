// UpdateGuildTagGoldenTests.cs: the send-site goldens of UpdateGuildTag 0xDF (no sub, S→C), recorded on the code before
// the family got its new-form model (rewrite Phase 4 lane L1b, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <see cref="GuildTags.Changed"/>: the character's guild tag {u64 character, str tag} to everyone on its landscape,
    /// the character included. <c>Golden/Packets/UpdateGuildTag/World-&lt;case&gt;-&lt;who&gt;.hex</c> records what the
    /// member, a player near it and one on another landscape were sent: with a guild ("Joined"), without ("Left"), and
    /// for a character that is not online here ("Offline", nothing sent).
    /// </summary>
    public sealed class UpdateGuildTagGoldenTests
    {
        private const uint Zone = 933;   // a landscape no other test uses
        private const ulong Member = 0x7D80_0DF1, Near = 0x7D80_0DF2, Far = 0x7D80_0DF3;

        public static IEnumerable<object[]> Cases => new[] { "Joined", "Left", "Offline" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Cases))]
        public void World_GuildTagChange_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            IGuildCache previous = SocialServices.GuildCache;
            var guilds = new OneGuild();
            var sessions = new List<WorldSession>();
            try
            {
                SetGuildCache(guilds);
                WorldSession member = In(world, sessions, Member, "Tagged", Zone, name != "Offline");
                WorldSession near = In(world, sessions, Near, "Nearby", Zone, true);
                WorldSession far = In(world, sessions, Far, "Faraway", Zone + 1, true);
                if (name != "Left")
                    guilds.Members.Add(Member);
                GuildTags.Changed(Member);
                foreach ((string who, WorldSession s) in new[] { ("Member", member), ("Near", near), ("Far", far) })
                    Golden.MatchPackets($"Packets/UpdateGuildTag/World-{name}-{who}", FakeWorld.Drain(s),
                        "UpdateGuildTag 0xDF from GuildTags.Changed: the packets this player was sent (UpdateGuildTagGoldenTests).");
            }
            finally
            {
                foreach (WorldSession s in sessions)
                    PlayerManager.PlayersForTests.Remove(s.Player);
                SetGuildCache(previous);
            }
        }

        private static WorldSession In(FakeWorld world, List<WorldSession> sessions, ulong guid, string name, uint zone, bool online)
        {
            WorldSession s = world.Session(guid, name);
            s.CharacterForTests.ZoneId = zone;
            s.Player.LoadingScreenDown = true;
            FakeWorld.Drain(s);
            if (online)
            {
                PlayerManager.PlayersForTests.Add(s.Player);
                sessions.Add(s);
            }
            return s;
        }

        private static void SetGuildCache(IGuildCache cache)
            => typeof(SocialServices).GetProperty(nameof(SocialServices.GuildCache))!.SetValue(null, cache);

        /// <summary>A guild cache with one guild for the given members.</summary>
        private sealed class OneGuild : IGuildCache
        {
            public readonly HashSet<ulong> Members = new();
            public ulong GuildIdOf(ulong character) => Members.Contains(character) ? 88u : 0;
            public ulong GuildIdByName(string name) => name == "Tag Makers" ? 88u : 0;
            public string GuildName(ulong guildId) => guildId == 88 ? "Tag Makers" : null;
            public List<Player> MembersOf(Player session) => new();
            public List<Player> OfficersOf(Player session) => new();
            public bool IsMuted(Player session, ushort channel) => false;
        }
    }
}

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// A login is shown to the others, and they to it, when its loading screen drops (ClientLoading 0x6C {0}), not at
    /// ClientFinishedLoading 15-25 s earlier (bug 2026-10-18: one client saw the other, the other did not).
    /// </summary>
    public class LoginIntroductionRuleTests : IDisposable
    {
        private readonly FakeWorld world = new();
        private readonly List<WorldSession> added = new();

        private static PlayerKeyed Loading => Private.Keyed(typeof(PlayerManager), "holds");

        /// <summary>A login hold as Enter makes it (its first drop report counts at once).</summary>
        private static object LoginHold(DateTime since)
        {
            object hold = Activator.CreateInstance(Private.Nested(typeof(PlayerManager), "Hold"))!;
            hold.GetType().GetField("Since")!.SetValue(hold, since);
            hold.GetType().GetField("ArmedAt")!.SetValue(hold, (DateTime?)since);
            return hold;
        }

        public void Dispose()
        {
            foreach (WorldSession s in added)
            {
                PlayerManager.PlayersForTests.Remove(s.Player);
                Loading.Remove(s);
            }
            world.Dispose();
        }

        /// <summary>A player in the world; <paramref name="loading"/>: its login loading screen is still up (as Enter holds it).</summary>
        private WorldSession InWorld(ulong guid, string name, bool loading)
        {
            WorldSession s = world.Session(guid, name);
            s.Player.LoadingScreenDown = !loading;
            PlayerManager.PlayersForTests.Add(s.Player);
            if (loading)
                Loading[s] = LoginHold(DateTime.UtcNow);
            added.Add(s);
            return s;
        }

        /// <summary>The guids of the characters this session was shown (AddLightweightPc), taken out of its queue.</summary>
        private static List<ulong> Shown(WorldSession session)
            => FakeWorld.Outgoing(session)
                .Where(p => p.Opcode is ZoneMessageOpcode.PlayerUpdateAddLightweightPcWire or ZoneMessageOpcode.PlayerUpdateAddLightweightPc)
                .Select(p => BitConverter.ToUInt64(p.Body, 0))
                .ToList();

        /// <summary>The session was shown exactly these characters (and nothing else) since the last check.</summary>
        private static void AssertShown(WorldSession session, params ulong[] guids)
        {
            List<ulong> shown = Shown(session);
            Assert.True(shown.SequenceEqual(guids), $"{session.Player.CharacterName} was shown [{string.Join(", ", shown)}]");
        }

        private static void Introduce(WorldSession viewer, WorldSession subject)
            => Private.Call(typeof(PlayerManager), "Introduce", viewer, subject);

        private static int PendingMovement(WorldSession session)
            => session.PendingMovementForTests.Count;

        [Theory]
        [InlineData(new byte[] { 0 }, true)]
        [InlineData(new byte[] { 1 }, false)]
        [InlineData(new byte[0], true)]
        public void ClientLoading_ZeroMeansTheScreenDropped(byte[] body, bool left)
            => Assert.Equal(left, Wire.Read<PlayerUpdateLoading>(body).Message.LoadingScreenGone);

        [Fact]
        public void WhileLoading_NobodyIsShownEitherWay()
        {
            WorldSession online = InWorld(0x7001, "Online", loading: false);
            WorldSession newcomer = InWorld(0x7002, "Newcomer", loading: true);

            Introduce(online, newcomer);
            Introduce(newcomer, online);

            Assert.Empty(Shown(online));
            Assert.Empty(Shown(newcomer));
        }

        [Fact]
        public void ScreenDrop_ShowsBothSidesOnce()
        {
            WorldSession online = InWorld(0x7011, "Online", loading: false);
            WorldSession newcomer = InWorld(0x7012, "Newcomer", loading: true);

            PlayerManager.LoadingScreenLeft(newcomer.Player);

            AssertShown(online, newcomer.Player.PlayerGuid);
            AssertShown(newcomer, online.Player.PlayerGuid);
            Assert.False(Loading.Contains(newcomer));

            // A second drop report (no hold: a later screen with nobody waiting) shows nothing again.
            PlayerManager.LoadingScreenLeft(newcomer.Player);
            Assert.Empty(Shown(online));
            Assert.Empty(Shown(newcomer));
        }

        [Fact]
        public void TwoLoading_MeetWhenTheSecondDrops()
        {
            WorldSession first = InWorld(0x7021, "First", loading: true);
            WorldSession second = InWorld(0x7022, "Second", loading: true);

            PlayerManager.LoadingScreenLeft(first.Player);
            Assert.Empty(Shown(first));
            Assert.Empty(Shown(second));

            PlayerManager.LoadingScreenLeft(second.Player);
            AssertShown(first, second.Player.PlayerGuid);
            AssertShown(second, first.Player.PlayerGuid);
        }

        [Fact]
        public void HandleLoading_OnlyTheFirstDropOfALoginShows()
        {
            WorldSession online = InWorld(0x7031, "Online", loading: false);
            WorldSession newcomer = InWorld(0x7032, "Newcomer", loading: true);

            FakeWorld.Feed(newcomer, Message(1));   // the loading state starting: nothing
            Assert.Empty(Shown(online));
            Assert.False(newcomer.Player.LoadingScreenDown);

            FakeWorld.Feed(newcomer, Message(0));
            Assert.True(newcomer.Player.LoadingScreenDown);
            AssertShown(online, newcomer.Player.PlayerGuid);
            AssertShown(newcomer, online.Player.PlayerGuid);

            // A later drop with no hold behind it (a pause screen, a re-zone already shown) sends nothing.
            FakeWorld.Feed(newcomer, Message(0));
            Assert.Empty(Shown(online));
            Assert.Empty(Shown(newcomer));
        }

        [Fact]
        public void Movement_IsNotRelayedToOrFromAPlayerStillLoading()
        {
            WorldSession online = InWorld(0x7041, "Online", loading: false);
            WorldSession newcomer = InWorld(0x7042, "Newcomer", loading: true);
            var body = new MovementFrame(new byte[] { 0x02, 1, 2, 3 });

            PlayerManager.RelayMovement(online.Player, body);
            PlayerManager.RelayMovement(newcomer.Player, body);
            Assert.Equal(0, PendingMovement(newcomer));
            Assert.Equal(0, PendingMovement(online));

            PlayerManager.LoadingScreenLeft(newcomer.Player);
            PlayerManager.RelayMovement(online.Player, body);
            PlayerManager.RelayMovement(newcomer.Player, body);
            Assert.Equal(1, PendingMovement(newcomer));
            Assert.Equal(1, PendingMovement(online));
        }

        [Fact]
        public void NoDropReport_ShownAfterTheLimit()
        {
            WorldSession online = InWorld(0x7051, "Online", loading: false);
            WorldSession newcomer = InWorld(0x7052, "Newcomer", loading: true);
            DateTime entered = (DateTime)Loading[newcomer]!.GetType().GetField("Since")!.GetValue(Loading[newcomer])!;

            Private.Call(typeof(PlayerManager), "ShowOverdue", entered + PlayerManager.LoadingShowLimit - TimeSpan.FromSeconds(1));
            Assert.Empty(Shown(online));

            Private.Call(typeof(PlayerManager), "ShowOverdue", entered + PlayerManager.LoadingShowLimit + TimeSpan.FromSeconds(1));
            AssertShown(online, newcomer.Player.PlayerGuid);
            AssertShown(newcomer, online.Player.PlayerGuid);
        }

        [Fact]
        public void HeldPlayerWhoLeft_IsForgotten()
        {
            WorldSession newcomer = InWorld(0x7061, "Newcomer", loading: true);
            PlayerManager.PlayersForTests.Remove(newcomer.Player);

            Private.Call(typeof(PlayerManager), "ShowOverdue", DateTime.UtcNow);

            Assert.False(Loading.Contains(newcomer));
        }

        /// <summary>The client's PlayerUpdate ClientLoading packet {u8 value} (26 00 6C 00 00 00, then the byte).</summary>
        private static byte[] Message(byte value) => ZoneWire.Of<PlayerUpdateLoading>(new[] { value });
    }
}

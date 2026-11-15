using static LandmarkEmulator.Tests.Support.PlayerGoldenWorld;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Goldens of the two other ways a session meets the world besides a login (docs/refactor-plan.md, "Phase 1 safety
    /// nets": the player rework moves the re-attach, the logout and the leave out of <see cref="WorldSession"/> into the
    /// player and a world-entry class; these files prove the move sent the same bytes in the same order). Written in the
    /// style of <see cref="PlayerLoginGoldenTests"/>: a <see cref="PlayerGoldenWorld"/>, the client's steps one by one,
    /// and per step every whole wire packet each of the two clients was sent (after a flush, as the client receives
    /// them), one file per step and client.
    ///
    /// <para><b>Re-attach</b> (<see cref="WorldSession.OnReattach"/>: the gateway hands back a connection it held while
    /// the zone was away). Bravo is in the world; Alpha's connection is attached again with its character loaded.
    /// <list type="bullet">
    ///   <item><c>Reattach/</c>, after a zone restart: <c>1-Reattach</c> (the character loaded, nothing sent),
    ///     <c>2-PositionReport</c> (the client's first full movement update: the re-zone to where it says it is, and the
    ///     player back in the list), <c>3-ClientIsReady</c> (the re-zone path of ClientIsReady: area definitions,
    ///     manifest, zone-in), <c>4-LoadingScreenDown</c> (ClientLoading {0}), <c>5-FirstSteps</c> (two walking updates:
    ///     the movement reaches Bravo);</item>
    ///   <item><c>ReattachTimeout/</c>: the client never reports its position (Alpha again); <c>1-Reattach</c>, <c>2-BeforeTheWait</c>
    ///     (a flush 1 s later: nothing yet), <c>3-AfterTheWait</c> (the flush once the 3 s wait is over re-zones it at the
    ///     saved position), <c>4-ClientIsReady</c>, <c>5-LoadingScreenDown</c>;</item>
    ///   <item><c>Transfer/</c>, an arrival from another world (cross-world travel): <c>1-Arrival</c> (OnReattach with
    ///     <c>transfer</c>; its first flush sends the player to the landscape's arrival at once, which the tests' empty
    ///     landscape list refuses with a system message), <c>2-ClientIsReady</c> (in the world where it is).</item>
    /// </list></para>
    ///
    /// <para><b>Logout and leave</b> (<see cref="CharacterSelectHandler.HandleClientLogout"/> → <see cref="WorldSession.OnDisconnect"/>,
    /// then the gateway's <see cref="WorldSession.LinkClosed"/> → <see cref="PlayerManager.Leave"/>). Alpha and Bravo are
    /// both in the world and introduced.
    /// <list type="bullet">
    ///   <item><c>Logout/</c>: <c>1-ClientLogout</c> (the connection is closed at once, nothing else),
    ///     <c>2-LinkClosed</c> (the player leaves: Bravo is told to remove it, friends and guild hear it is offline),
    ///     <c>3-LinkClosedAgain</c> (a second close does nothing);</item>
    ///   <item><c>DroppedWhileLoading/</c>: Alpha logged in and sent ClientIsReady but never entered the world when its
    ///     connection closed (<c>1-LinkClosed</c>: only its per-session state is forgotten, nobody is told).</item>
    /// </list></para>
    ///
    /// <para><b>Determinism</b> as for the login burst: manual clock, seeded random numbers, reset statics, the empty
    /// database, the fixture tables; each scenario runs twice and must give the same bytes before it is compared with its
    /// golden.</para>
    ///
    /// <para><b>Re-recording.</b> Only for a deliberate layout change, in a tests-only commit:
    /// <c>GOLDEN_RECORD=1 TEST_FILTER=PlayerSessionEndGolden tools/refactor/buildq.sh test</c> (Golden/README.md).</para>
    /// </summary>
    public sealed class PlayerSessionEndGoldenTests : IDisposable
    {
        public void Dispose() => FakeWorld.Reset();

        private const string Area = "Player";

        /// <summary>Where Alpha's client says it is after the zone restart: a few metres from Bravo's saved spot.</summary>
        private static readonly Vector3 AlphaAt = new(10f, 20f, -5f);

        private sealed record Step(string Name, List<byte[]> Subject, List<byte[]> Observer);

        /// <summary>Runs the steps of one scenario, collecting each step's packets for both clients.</summary>
        private sealed class Steps
        {
            private readonly WorldSession subject, observer;
            public readonly List<Step> List = new();

            public Steps(WorldSession subject, WorldSession observer)
            {
                this.subject = subject;
                this.observer = observer;
            }

            public void Run(string name, Action action)
            {
                action();
                List.Add(new Step(name, FakeWorld.Drain(subject), FakeWorld.Drain(observer)));
            }
        }

        private static void Ready(WorldSession s) => FakeWorld.Feed(s, ZoneWire.Of<ClientIsReady>(Array.Empty<byte>()));

        private static void LoadingDown(WorldSession s) => FakeWorld.Feed(s, ZoneWire.Of<PlayerUpdateLoading>(new byte[] { 0 }));

        // ------------------------------------------------------------------------------------------------ re-attach

        /// <summary>A re-attach after a zone restart, the client reporting its position (see the class summary).</summary>
        private static List<Step> Reattach()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession bravo = world.InWorld(Bravo);
            WorldSession alpha = world.Connect(Alpha);
            var steps = new Steps(alpha, bravo);
            steps.Run("1-Reattach", () => alpha.OnReattach(Character(Alpha)));
            steps.Run("2-PositionReport", () => FakeWorld.Feed(alpha,
                PlayerGoldenFrames.Full(AlphaAt, Quaternion.Identity, Vector3.Zero, PlayerGoldenFrames.OnGround, sequence: 1),
                Channel.PositionUpdate));
            steps.Run("3-ClientIsReady", () => Ready(alpha));
            steps.Run("4-LoadingScreenDown", () => LoadingDown(alpha));
            steps.Run("5-FirstSteps", () =>
            {
                FakeWorld.Feed(alpha, PlayerGoldenFrames.Move(AlphaAt + new Vector3(0.5f, 0f, 0f), new Vector3(2f, 0f, 0f), sequence: 2),
                    Channel.PositionUpdate);
                FakeWorld.Feed(alpha, PlayerGoldenFrames.Move(AlphaAt + new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f), sequence: 3),
                    Channel.PositionUpdate);
            });
            return steps.List;
        }

        /// <summary>A re-attach whose client never reports its position: re-zoned at the saved spot after the wait.</summary>
        private static List<Step> ReattachTimeout()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession bravo = world.InWorld(Bravo);
            // Alpha, not Charlie: Charlie's account is signed in to the store when its re-zone finishes, and the sign-in
            // URL carries a random token (security randomness, deliberately not seeded: docs/refactor-plan.md).
            WorldSession alpha = world.Connect(Alpha);
            var steps = new Steps(alpha, bravo);
            steps.Run("1-Reattach", () => alpha.OnReattach(Character(Alpha)));
            steps.Run("2-BeforeTheWait", () => world.World.Advance(1000));
            steps.Run("3-AfterTheWait", () => world.World.Advance(2000));
            steps.Run("4-ClientIsReady", () => Ready(alpha));
            steps.Run("5-LoadingScreenDown", () => LoadingDown(alpha));
            return steps.List;
        }

        /// <summary>An arrival from another world: placed at once by the first flush.</summary>
        private static List<Step> Transfer()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession bravo = world.InWorld(Bravo);
            WorldSession alpha = world.Connect(Alpha);
            var steps = new Steps(alpha, bravo);
            steps.Run("1-Arrival", () => alpha.OnReattach(Character(Alpha), transfer: true));
            steps.Run("2-ClientIsReady", () => Ready(alpha));
            return steps.List;
        }

        // ------------------------------------------------------------------------------------------------ logout

        /// <summary>A logout from the world: ClientLogout, then the gateway's connection-closed (see the class summary).</summary>
        private static List<Step> Logout()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession bravo = world.InWorld(Bravo);
            WorldSession alpha = world.InWorld(Alpha, bravo);
            var steps = new Steps(alpha, bravo);
            steps.Run("1-ClientLogout", () => FakeWorld.Feed(alpha, ZoneWire.Of<ClientLogout>(Array.Empty<byte>())));
            steps.Run("2-LinkClosed", () => alpha.LinkClosed());
            steps.Run("3-LinkClosedAgain", () => alpha.LinkClosed());
            return steps.List;
        }

        /// <summary>A connection that closes after ClientIsReady, before the player entered the world.</summary>
        private static List<Step> DroppedWhileLoading()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession bravo = world.InWorld(Bravo);
            WorldSession alpha = world.LoggedIn(Alpha);
            Ready(alpha);
            FakeWorld.Drain(alpha);
            FakeWorld.Drain(bravo);
            var steps = new Steps(alpha, bravo);
            steps.Run("1-LinkClosed", () => alpha.LinkClosed());
            return steps.List;
        }

        // ------------------------------------------------------------------------------------------------ goldens

        /// <summary>Runs a scenario twice (same bytes required), then compares every step with its goldens.</summary>
        private static List<Step> Match(string scenario, Func<List<Step>> run, string subjectFolder, string what)
        {
            List<Step> first = run();
            List<Step> second = run();
            PlayerGoldenAssert.SameSteps(first.Select(s => (s.Name, s.Subject, s.Observer)).ToList(),
                second.Select(s => (s.Name, s.Subject, s.Observer)).ToList());
            foreach (Step step in first)
            {
                Golden.MatchPackets($"{Area}/{scenario}/{subjectFolder}/{step.Name}", step.Subject,
                    $"{what}, step {step.Name}: what {subjectFolder.Split('-')[1]} was sent (Rules/PlayerSessionEndGoldenTests.cs).");
                Golden.MatchPackets($"{Area}/{scenario}/Observer-Bravo/{step.Name}", step.Observer,
                    $"{what}, step {step.Name}: what Bravo, in the world nearby, was sent (Rules/PlayerSessionEndGoldenTests.cs).");
            }
            return first;
        }

        private static bool Sent(List<byte[]> packets, ZoneMessageOpcode opcode)
            => packets.Any(p => PlayerGoldenAssert.OpcodeOf(p) == opcode);

        [Fact]
        public void Reattach_AfterAZoneRestart_RezonesWhereTheClientIs()
        {
            List<Step> steps = Match("Reattach", Reattach, "Reattacher-Alpha", "Re-attach after a zone restart");
            // Not an empty recording: no login packets at the re-attach, the re-zone at the position report, Bravo sees Alpha move.
            Assert.False(Sent(steps[0].Subject, ZoneMessageOpcode.SendSelfToClient));
            Assert.True(Sent(steps[1].Subject, ZoneMessageOpcode.ClientBeginZoning));
            Assert.True(Sent(steps[4].Observer, ZoneMessageOpcode.PlayerUpdatePosition));
        }

        [Fact]
        public void Reattach_WithoutAPositionReport_RezonesAtTheSavedSpotAfterTheWait()
        {
            List<Step> steps = Match("ReattachTimeout", ReattachTimeout, "Reattacher-Alpha", "Re-attach without a position report");
            Assert.False(Sent(steps[1].Subject, ZoneMessageOpcode.ClientBeginZoning));
            Assert.True(Sent(steps[2].Subject, ZoneMessageOpcode.ClientBeginZoning));
        }

        [Fact]
        public void Reattach_ArrivalFromAnotherWorld_IsPlacedAtOnce()
        {
            List<Step> steps = Match("Transfer", Transfer, "Arrival-Alpha", "Arrival from another world");
            // The tests load no landscape list: the arrival's travel is refused with a system message, as on a server
            // without one; the client's ClientIsReady then brings the player into the world where it is.
            Assert.True(Sent(steps[0].Subject, ZoneMessageOpcode.ShowSystemMessage));
            Assert.True(Sent(steps[1].Observer, ZoneMessageOpcode.PlayerUpdateAddLightweightPcWire));
        }

        [Fact]
        public void Logout_ClientLogoutThenLinkClosed_TheObserverIsTold()
        {
            List<Step> steps = Match("Logout", Logout, "Leaver-Alpha", "Logout");
            Assert.True(Sent(steps[1].Observer, ZoneMessageOpcode.PlayerUpdateRemovePlayerWire));
            Assert.Empty(steps[2].Subject);
            Assert.Empty(steps[2].Observer);
        }

        [Fact]
        public void Logout_DroppedWhileLoading_NobodyIsTold()
        {
            List<Step> steps = Match("DroppedWhileLoading", DroppedWhileLoading, "Leaver-Alpha", "Connection closed while loading");
            Assert.Empty(steps[0].Observer);
        }
    }
}

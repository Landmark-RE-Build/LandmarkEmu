namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// A re-zone (ClientBeginZoning: long teleport, landscape / Spire travel, cavern trip, travel to a friend) shows its
    /// own GameStateLoading screen, which drops 15-25 s after the zone-in (ClientIsReady) like a login's. The re-zoned
    /// player and the landscape's players meet when that screen's ClientLoading 0x6C {0} arrives, once each way; a viewer
    /// who kept seeing the player through a same-landscape re-zone is not sent it again. Short moves are not held.
    /// </summary>
    public class RezoneIntroductionRuleTests : IDisposable
    {
        private const uint Home = 406, Other = 130;

        private readonly FakeWorld world = new();
        private readonly List<WorldSession> added = new();

        private static PlayerKeyed Holds => Private.Keyed(typeof(PlayerManager), "holds");

        public void Dispose()
        {
            foreach (WorldSession s in added)
            {
                PlayerManager.PlayersForTests.Remove(s.Player);
                Holds.Remove(s);
                PlayerKeyed shortMoves = Private.Keyed(typeof(Teleport), "shortMoves");
                lock (shortMoves.Lock)
                    shortMoves.Remove(s);
            }
            world.Dispose();
        }

        /// <summary>A player in the world on <paramref name="zone"/>, its login screen long gone.</summary>
        private WorldSession InWorld(ulong guid, string name, uint zone = Home)
        {
            WorldSession s = world.Session(guid, name);
            SetZone(s, zone);
            s.Player.LoadingScreenDown = true;
            PlayerManager.PlayersForTests.Add(s.Player);
            added.Add(s);
            FakeWorld.Outgoing(s);
            return s;
        }

        /// <summary>The landscape, set without the database save of Player.SetZone.</summary>
        private static void SetZone(WorldSession s, uint zone)
        {
            var character = s.CharacterForTests;
            character.ZoneId = zone;
        }

        private static List<ulong> Shown(WorldSession session)
            => FakeWorld.Outgoing(session)
                .Where(p => p.Opcode is ZoneMessageOpcode.PlayerUpdateAddLightweightPcWire or ZoneMessageOpcode.PlayerUpdateAddLightweightPc)
                .Select(p => BitConverter.ToUInt64(p.Body, 0))
                .ToList();

        private static void AssertShown(WorldSession session, params ulong[] guids)
        {
            List<ulong> shown = Shown(session);
            Assert.True(shown.SequenceEqual(guids), $"{session.Player.CharacterName} was shown [{string.Join(", ", shown)}]");
        }

        private static void Introduce(WorldSession viewer, WorldSession subject)
            => Private.Call(typeof(PlayerManager), "Introduce", viewer, subject);

        private static void Started(WorldSession s, bool changedLandscape = false)
            => PlayerManager.RezoneStarted(s.Player, changedLandscape);

        private static int PendingMovement(WorldSession session)
        {
            var pending = session.PendingMovementForTests;
            lock (pending)
            {
                int n = pending.Count;
                pending.Clear();
                return n;
            }
        }

        /// <summary>The client's PlayerUpdate ClientLoading packet {u8 value} (26 00 6C 00 00 00, then the byte).</summary>
        private static byte[] Loading(byte value) => ZoneWire.Of<PlayerUpdateLoading>(new[] { value });

        [Fact]
        public void SameLandscape_RezonedClientSeesTheOthersAtTheDrop_OthersAreNotSentItAgain()
        {
            WorldSession watcher = InWorld(0x7101, "Watcher");
            WorldSession traveller = InWorld(0x7102, "Traveller");

            Started(traveller);
            Assert.True(PlayerManager.IsHeld(traveller.Player));
            Introduce(traveller, watcher);   // what Reintroduce would send at the zone-in
            Assert.Empty(Shown(traveller));

            PlayerManager.ZoneInDone(traveller.Player);   // zone-done flags out (ZoneIn.FinishZoneIn)
            Assert.Empty(Shown(traveller));

            FakeWorld.Feed(traveller, Loading(0));
            Assert.False(PlayerManager.IsHeld(traveller.Player));
            AssertShown(traveller, watcher.Player.PlayerGuid);
            AssertShown(watcher);   // it saw the traveller all along: no second AddLightweightPc
        }

        [Fact]
        public void OtherLandscape_BothSidesMeetOnceAtTheDrop()
        {
            WorldSession local = InWorld(0x7111, "Local", Other);
            WorldSession left = InWorld(0x7112, "LeftBehind", Home);
            WorldSession traveller = InWorld(0x7113, "Traveller", Home);

            Started(traveller, changedLandscape: true);
            SetZone(traveller, Other);
            Introduce(local, traveller);   // what ChangedZone does for the new landscape's players
            Assert.Empty(Shown(local));

            PlayerManager.ZoneInDone(traveller.Player);
            PlayerManager.LoadingScreenLeft(traveller.Player);

            AssertShown(local, traveller.Player.PlayerGuid);
            AssertShown(traveller, local.Player.PlayerGuid);
            AssertShown(left);
        }

        [Fact]
        public void ADropReportBeforeTheZoneIn_IsThePreviousScreens_AndIgnored()
        {
            WorldSession watcher = InWorld(0x7121, "Watcher");
            WorldSession traveller = InWorld(0x7122, "Traveller");

            Started(traveller);
            FakeWorld.Feed(traveller, Loading(1));   // this load's screen coming up: nothing
            FakeWorld.Feed(traveller, Loading(0));   // a {0} before the zone-in: an earlier screen's
            Assert.True(PlayerManager.IsHeld(traveller.Player));
            Assert.Empty(Shown(traveller));

            PlayerManager.ZoneInDone(traveller.Player);
            FakeWorld.Feed(traveller, Loading(0));
            Assert.False(PlayerManager.IsHeld(traveller.Player));
            AssertShown(traveller, watcher.Player.PlayerGuid);
        }

        [Fact]
        public void WhileHeld_NoMovementEitherWay_AndTheArrivalPositionOnlyToThoseWhoSeeIt()
        {
            WorldSession watcher = InWorld(0x7131, "Watcher");
            WorldSession traveller = InWorld(0x7132, "Traveller");
            Started(traveller);
            WorldSession late = InWorld(0x7133, "Late");   // came online during the load: never shown the traveller
            var body = new MovementFrame(new byte[] { 0x02, 1, 2, 3 });

            PlayerManager.RelayMovement(traveller.Player, body);
            PlayerManager.RelayMovement(watcher.Player, body);
            Assert.Equal(0, PendingMovement(watcher));
            Assert.Equal(0, PendingMovement(traveller));
            Assert.Equal(1, PendingMovement(late));   // the watcher's own movement: the two see each other

            PlayerManager.ShowPosition(traveller.Player);   // Teleport.FinishRezone
            Assert.Equal(1, PendingMovement(watcher));
            Assert.Equal(0, PendingMovement(late));

            PlayerManager.ZoneInDone(traveller.Player);
            PlayerManager.LoadingScreenLeft(traveller.Player);
            AssertShown(late, traveller.Player.PlayerGuid);
            AssertShown(watcher);
            AssertShown(traveller, watcher.Player.PlayerGuid, late.Player.PlayerGuid);

            PlayerManager.RelayMovement(traveller.Player, body);
            Assert.Equal(1, PendingMovement(watcher));
            Assert.Equal(1, PendingMovement(late));
        }

        [Fact]
        public void TwoReZoning_MeetOnceWhenTheSecondDrops()
        {
            WorldSession first = InWorld(0x7141, "First");
            WorldSession second = InWorld(0x7142, "Second");

            Started(first);
            Started(second);   // its client drops First too, so First no longer counts as seeing... and vice versa

            PlayerManager.ZoneInDone(first.Player);
            PlayerManager.LoadingScreenLeft(first.Player);
            Assert.Empty(Shown(first));
            Assert.Empty(Shown(second));

            PlayerManager.ZoneInDone(second.Player);
            PlayerManager.LoadingScreenLeft(second.Player);
            AssertShown(first, second.Player.PlayerGuid);
            AssertShown(second, first.Player.PlayerGuid);
        }

        [Fact]
        public void AViewerWhoReZones_IsShownTheHeldPlayerAgainAtItsDrop()
        {
            WorldSession traveller = InWorld(0x7151, "Traveller");
            WorldSession viewer = InWorld(0x7152, "Viewer");

            Started(traveller);   // Viewer saw Traveller
            Started(viewer);      // ...until its own re-zone deleted every entity on its client

            PlayerManager.ZoneInDone(viewer.Player);
            PlayerManager.LoadingScreenLeft(viewer.Player);
            Assert.Empty(Shown(viewer));   // Traveller is still held

            PlayerManager.ZoneInDone(traveller.Player);
            PlayerManager.LoadingScreenLeft(traveller.Player);
            AssertShown(viewer, traveller.Player.PlayerGuid);
            AssertShown(traveller, viewer.Player.PlayerGuid);
        }

        [Fact]
        public void AReZoneQueuedBehindTheLast_ContinuesTheHold()
        {
            WorldSession watcher = InWorld(0x7161, "Watcher");
            WorldSession traveller = InWorld(0x7162, "Traveller");

            Started(traveller);
            PlayerManager.ZoneInDone(traveller.Player);
            Started(traveller);   // a retarget / queued re-zone goes out before the first screen dropped
            PlayerManager.LoadingScreenLeft(traveller.Player);   // the first screen's drop report
            Assert.True(PlayerManager.IsHeld(traveller.Player));

            PlayerManager.ZoneInDone(traveller.Player);
            PlayerManager.LoadingScreenLeft(traveller.Player);
            AssertShown(traveller, watcher.Player.PlayerGuid);
            AssertShown(watcher);
        }

        [Fact]
        public void AReZoneDuringTheLoginScreen_WaitsForTheReZonesZoneIn()
        {
            WorldSession online = InWorld(0x7171, "Online");
            WorldSession newcomer = InWorld(0x7172, "Newcomer");
            newcomer.Player.LoadingScreenDown = false;
            var hold = Activator.CreateInstance(Private.Nested(typeof(PlayerManager), "Hold"))!;
            hold.GetType().GetField("ArmedAt")!.SetValue(hold, (DateTime?)DateTime.UtcNow);
            Holds[newcomer] = hold;   // as Enter holds a login

            Started(newcomer);   // e.g. moved to a Starting Location at zone-in
            PlayerManager.LoadingScreenLeft(newcomer.Player);
            Assert.True(PlayerManager.IsHeld(newcomer.Player));

            PlayerManager.ZoneInDone(newcomer.Player);
            PlayerManager.LoadingScreenLeft(newcomer.Player);
            AssertShown(newcomer, online.Player.PlayerGuid);
            AssertShown(online, newcomer.Player.PlayerGuid);   // it never saw the newcomer
        }

        [Fact]
        public void NoDropReport_ShownAfterTheLimits()
        {
            WorldSession watcher = InWorld(0x7181, "Watcher", Other);
            WorldSession armed = InWorld(0x7182, "Armed");
            WorldSession stuck = InWorld(0x7183, "Stuck");
            Started(armed, changedLandscape: true);
            SetZone(armed, Other);
            PlayerManager.ZoneInDone(armed.Player);
            Started(stuck, changedLandscape: true);
            SetZone(stuck, Other);
            DateTime now = DateTime.UtcNow;

            Private.Call(typeof(PlayerManager), "ShowOverdue", now + PlayerManager.LoadingShowLimit - TimeSpan.FromSeconds(1));
            Assert.Empty(Shown(watcher));

            Private.Call(typeof(PlayerManager), "ShowOverdue", now + PlayerManager.LoadingShowLimit + TimeSpan.FromSeconds(1));
            AssertShown(watcher, armed.Player.PlayerGuid);
            Assert.True(PlayerManager.IsHeld(stuck.Player));   // never reached its zone-in: the longer limit

            Private.Call(typeof(PlayerManager), "ShowOverdue", now + PlayerManager.RezoneHoldLimit + TimeSpan.FromSeconds(1));
            AssertShown(watcher, stuck.Player.PlayerGuid);
            Assert.False(PlayerManager.IsHeld(stuck.Player));
        }

        [Fact]
        public void AHeldPlayerWhoTimesOut_IsForgotten()
        {
            WorldSession traveller = InWorld(0x7191, "Traveller");
            Started(traveller);
            PlayerManager.PlayersForTests.Remove(traveller.Player);   // PruneDead → Leave (dead-client timeout)

            Private.Call(typeof(PlayerManager), "ShowOverdue", DateTime.UtcNow);

            Assert.False(PlayerManager.IsHeld(traveller.Player));
        }

        [Fact]
        public void NotInTheWorldYet_NotHeldByTheReZone()
        {
            // An arrival from another world or a re-attach: Enter holds it at its zone-in instead.
            WorldSession arriving = world.Session(0x71A1, "Arriving");
            added.Add(arriving);
            Started(arriving);
            Assert.False(PlayerManager.IsHeld(arriving.Player));
        }

        [Fact]
        public void AShortMove_IsNotHeld()
        {
            WorldSession watcher = InWorld(0x71B1, "Watcher");
            WorldSession hopper = InWorld(0x71B2, "Hopper");
            Vector3 start = hopper.Player.Position;

            Teleport.To(hopper.Player, start + new Vector3(10f, 0f, 0f), snapToGround: false);
            Assert.False(PlayerManager.IsHeld(hopper.Player));
            Assert.True(Teleport.IsShortMovePending(hopper.Player));

            // (A long one goes through Teleport.RezoneNow → PlayerManager.RezoneStarted, the rules above; RezoneNow
            // itself needs the Environment Server for the terrain manifest, which tests don't run.)
            Introduce(watcher, hopper);
            AssertShown(watcher, hopper.Player.PlayerGuid);
        }
    }
}

using static LandmarkEmulator.Tests.Support.PlayerGoldenWorld;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Goldens of the movement path (docs/refactor-plan.md: the player rework moves the PositionUpdate branch of
    /// <see cref="WorldSession"/>'s receive into the player, and the packet rework turns movement frames into models):
    /// what the server keeps from each frame and what the mover and an observer are sent.
    ///
    /// <para><see cref="MovementReplay_MoverAndObserver"/>: Bravo (the mover) and Alpha (the observer, a few metres away)
    /// are in the world; a scripted series of frames (<see cref="PlayerGoldenFrames"/>: full bodies standing, jumping and
    /// sitting, walking updates, turns, a state-only update, a teleport's arrival with a stale and a fresh position, and
    /// a frame too short to read) goes in on Bravo's PositionUpdate channel one at a time. After each frame the golden
    /// lists Bravo's state as the rest of the server reads it (Position, Facing, LastVelocity, MovementState, IsArriving,
    /// LastFullMovement) and every packet the two clients were sent at the next flush (the observer's
    /// PlayerUpdatePosition carries the frame in the remote frame).</para>
    /// <para><see cref="ToRemoteFrame_Frames"/>: <see cref="MovementFrame.ToRemote"/> (PositionUpdate.ToRemoteFrame until
    /// rewrite step W3.3; the golden's header keeps that name) of every frame type with the
    /// world's offset, a zero offset and an odd one.</para>
    /// <para>Re-record only for a deliberate change: <c>GOLDEN_RECORD=1 TEST_FILTER=PlayerMovementGolden
    /// tools/refactor/buildq.sh test</c>.</para>
    /// </summary>
    public sealed class PlayerMovementGoldenTests : IDisposable
    {
        public void Dispose() => FakeWorld.Reset();

        private static readonly Vector3 Start = Bravo.Position;
        private static readonly Vector3 Far = new(812.5f, 44f, -1290.25f);

        /// <summary>The scripted frames, in order: (label, frame) or a server action between them (frame null).</summary>
        private static List<(string Label, byte[] Frame, Action<Player> Server)> Script()
        {
            Quaternion facing = Bravo.Rotation, turned = Quaternion.CreateFromAxisAngle(Vector3.UnitY, 2.0f);
            uint n = 10;
            return new()
            {
                ("full, standing", PlayerGoldenFrames.Full(Start, facing, Vector3.Zero, PlayerGoldenFrames.OnGround, n++), null),
                ("walk", PlayerGoldenFrames.Move(Start + new Vector3(0.6f, 0f, 0f), new Vector3(3f, 0f, 0f), n++), null),
                ("walk", PlayerGoldenFrames.Move(Start + new Vector3(1.2f, 0f, 0.05f), new Vector3(3f, 0f, 0.25f), n++), null),
                ("turn", PlayerGoldenFrames.Turn(turned, n++), null),
                ("state only, walking", PlayerGoldenFrames.State(PlayerGoldenFrames.Walking, n++), null),
                ("full, jumping", PlayerGoldenFrames.Full(Start + new Vector3(1.5f, 1.25f, 0f), turned, new Vector3(2f, 6.5f, 0f),
                    PlayerGoldenFrames.Jumping, n++), null),
                ("walk backwards (negative values)", PlayerGoldenFrames.Move(Start + new Vector3(-2.25f, 0f, -0.75f), new Vector3(-1.5f, 0f, -0.5f), n++), null),
                ("full, sitting down", PlayerGoldenFrames.Full(Start + new Vector3(-2.25f, 0f, -0.75f), turned, Vector3.Zero,
                    PlayerGoldenFrames.Sitting, n++), null),
                ("full, standing up", PlayerGoldenFrames.Full(Start + new Vector3(-2.25f, 0f, -0.75f), turned, Vector3.Zero,
                    PlayerGoldenFrames.OnGround, n++), null),
                ("server: teleport far away (SetPosition)", null, s => s.SetPosition(Far)),
                ("walk, still at the old spot (stale, ignored)", PlayerGoldenFrames.Move(Start, Vector3.Zero, n++), null),
                ("full, at the destination (ends the arrival)", PlayerGoldenFrames.Full(Far + new Vector3(0.5f, 0f, 0f), facing, Vector3.Zero,
                    PlayerGoldenFrames.OnGround, n++), null),
                ("too short to read", new byte[] { 0x02, 1, 0, 0 }, null),
                ("unknown type 7", new byte[] { 0x07, 2, 0, 0, 0, 0, 0x10, 0x20 }, null),
            };
        }

        private static string Replay()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession alpha = world.InWorld(Alpha);
            WorldSession bravo = world.InWorld(Bravo, alpha);
            // The observer stands next to the mover's start (in its stream range) throughout.
            FakeWorld.Feed(alpha, PlayerGoldenFrames.Full(Start + new Vector3(4f, 0f, 3f), Quaternion.Identity, Vector3.Zero,
                PlayerGoldenFrames.OnGround, 99), Channel.PositionUpdate);
            FakeWorld.Drain(alpha);
            FakeWorld.Drain(bravo);

            var text = new StringBuilder();
            int step = 0;
            foreach ((string label, byte[] frame, Action<Player> server) in Script())
            {
                text.Append($"step {++step}: {label}\n");
                if (frame != null)
                {
                    text.Append("  frame: ").Append(Convert.ToHexString(frame)).Append('\n');
                    FakeWorld.Feed(bravo, frame, Channel.PositionUpdate);
                }
                else
                    server(bravo.Player);
                text.Append($"  mover: position {V(bravo.Player.Position)} facing {Q(bravo.Player.Facing)} velocity {V(bravo.Player.LastVelocity)} ")
                    .Append($"state 0x{bravo.Player.MovementState:X} arriving {bravo.Player.IsArriving}\n");
                text.Append("  last full movement: ").Append(bravo.Player.LastFullMovement == null ? "none" : Convert.ToHexString(bravo.Player.LastFullMovement)).Append('\n');
                foreach ((string who, WorldSession s) in new[] { ("mover", bravo), ("observer", alpha) })
                    foreach (byte[] packet in FakeWorld.Drain(s))
                        text.Append($"  {who} sent: ").Append(PlayerGoldenAssert.Line(packet)).Append('\n');
            }
            return text.ToString();
        }

        /// <summary>Numbers as text the same on every machine (invariant culture, shortest round-trip form).</summary>
        private static string F(float v) => v.ToString("R", CultureInfo.InvariantCulture);
        private static string V(Vector3 v) => $"({F(v.X)}, {F(v.Y)}, {F(v.Z)})";
        private static string Q(Quaternion q) => $"({F(q.X)}, {F(q.Y)}, {F(q.Z)}, {F(q.W)})";

        [Fact]
        public void MovementReplay_MoverAndObserver()
        {
            string first = Replay(), second = Replay();
            PlayerGoldenAssert.SameText("movement replay", first, second);
            Assert.Contains("observer sent: PlayerUpdatePosition", first);
            Golden.MatchText("Player/Movement/Replay", first,
                "Movement replay: Bravo moves, Alpha watches (Rules/PlayerMovementGoldenTests.cs); per step the frame, Bravo's state, the packets sent.");
        }

        [Fact]
        public void ToRemoteFrame_Frames()
        {
            var offsets = new (string Name, Vector3 Offset)[]
            {
                ("world offset", WorldFrame.RemoteOffset),
                ("zero", Vector3.Zero),
                ("odd (-1.005, 0.5, 12345.678)", new Vector3(-1.005f, 0.5f, 12345.678f)),
            };
            var text = new StringBuilder();
            foreach ((string label, byte[] frame, _) in Script().Where(s => s.Frame != null))
            {
                text.Append(label).Append(": ").Append(Convert.ToHexString(frame)).Append('\n');
                foreach ((string name, Vector3 offset) in offsets)
                    text.Append("  ").Append(name).Append(": ").Append(Convert.ToHexString(new MovementFrame(frame).ToRemote(offset).Bytes)).Append('\n');
            }
            Golden.MatchText("Player/Movement/ToRemoteFrame", text.ToString(),
                "PositionUpdate.ToRemoteFrame of the replay's frames (Rules/PlayerMovementGoldenTests.cs): input, then per offset the output.");
        }
    }
}

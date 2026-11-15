namespace LandmarkEmulator.Tests.Harness
{
    /// <summary>
    /// Self-tests of <see cref="FakeWorld.Reset"/> (docs/refactor-plan.md, step 1a-det): a new FakeWorld starts without
    /// what earlier tests left in the game's statics, and its deterministic mode runs on the manual clock and the seeded
    /// random source until it is disposed.
    /// </summary>
    public sealed class FakeWorldResetTests : IDisposable
    {
        public void Dispose() => FakeWorld.Reset();

        [Fact]
        public void ANewWorld_HasNoPlayersTimersOrIdsLeftFromBefore()
        {
            using (var earlier = new FakeWorld())
            {
                WorldSession left = earlier.Session(0x7F00_0001, "Leftover");
                PlayerManager.PlayersForTests.Add(left.Player);
                Projectiles.NewId();
                Projectiles.NewId();
                Assert.Single(PlayerManager.Snapshot());
            }
            Assert.Equal(1, PlayerManager.Snapshot().Count, "disposing a world does not reset (the next one does)");

            using var world = new FakeWorld();
            Assert.Empty(PlayerManager.Snapshot());
            Assert.Equal(1u, Projectiles.NewId());
        }

        [Fact]
        public void ADeterministicWorld_RunsOnTheManualClockAndTheSeed_UntilDisposed()
        {
            uint roll;
            using (var world = new FakeWorld(deterministic: true))
            {
                Assert.Equal(ManualClock.DefaultStart, GameClock.UtcNow);
                Assert.Equal(FakeWorld.DefaultSeed, Assert.IsType<SeededRandom>(GameRandom.Shared).Seed);
                world.Advance(1500);
                Assert.Equal(ManualClock.DefaultStart.AddMilliseconds(1500), GameClock.UtcNow);
                roll = (uint)GameRandom.Shared.Next();
            }
            Assert.Null(GameClock.SourceForTests);
            Assert.Same(Random.Shared, GameRandom.Shared);

            using (new FakeWorld(deterministic: true))
                Assert.Equal(roll, (uint)GameRandom.Shared.Next(), "the same seed again: the same first roll");
        }

        [Fact]
        public void Advance_NeedsADeterministicWorld()
        {
            using var world = new FakeWorld();
            Assert.Throws<InvalidOperationException>(() => world.Advance(10));
        }
    }
}

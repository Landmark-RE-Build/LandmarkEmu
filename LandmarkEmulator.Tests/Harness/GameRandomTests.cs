namespace LandmarkEmulator.Tests.Harness
{
    /// <summary>
    /// Self-tests of the game randomness seam (Shared/GameRandom.cs) and the test generator (<see cref="SeededRandom"/>):
    /// the production default is <see cref="Random.Shared"/> itself, a seed repeats the same rolls, and a roll the
    /// server makes (a session's cast-key seed) follows the seed. Every test puts the default back.
    /// </summary>
    public sealed class GameRandomTests : IDisposable
    {
        public void Dispose() => Determinism.Unseed();

        [Fact]
        public void WithoutASeed_TheGameRandom_IsRandomShared()
        {
            Determinism.Unseed();
            Assert.Null(GameRandom.SeededForTests);
            Assert.Same(Random.Shared, GameRandom.Shared);
        }

        [Fact]
        public void TheSameSeed_GivesTheSameRolls_InTheSameOrder()
        {
            static string Rolls()
            {
                Random r = GameRandom.Shared;
                var bytes = new byte[4];
                r.NextBytes(bytes);
                return $"{r.Next()} {r.Next(10)} {r.Next(5, 9)} {r.NextInt64(1L << 40)} {r.NextSingle():R} {r.NextDouble():R} "
                    + Convert.ToHexString(bytes);
            }
            Determinism.Seed(1234);
            string first = Rolls();
            Determinism.Seed(1234);
            Assert.Equal(first, Rolls());
            Determinism.Seed(1235);
            Assert.NotEqual(first, Rolls());
        }

        [Fact]
        public void ARollOfTheServer_FollowsTheSeed()
        {
            using var world = new FakeWorld();
            Determinism.Seed(42);
            uint a = world.Session(0x100, "SeedA").Player.CastKeySeed;
            Determinism.Seed(42);
            uint b = world.Session(0x101, "SeedB").Player.CastKeySeed;
            Assert.Equal(a, b, "Player.CastKeySeed draws from GameRandom.Shared");
            Assert.True((a & 0x80000000u) != 0, "the high bit is still set as before");
        }
    }
}

namespace LandmarkEmulator.Shared
{
    /// <summary>
    /// The one source of game randomness (docs/refactor-plan.md, Part 1 step 1a-det): loot rolls, damage spread,
    /// creature wander times, dice, spawn spots, cast-key seeds and the like. Game code takes its numbers from
    /// <see cref="Shared"/> instead of <see cref="Random.Shared"/> or a <c>new Random()</c> of its own.
    ///
    /// <para><b>In production nothing changes.</b> <see cref="Shared"/> is <see cref="Random.Shared"/>: the same
    /// thread-safe, unseeded generator, so every roll has the same distribution as before. (A few classes used to keep a
    /// private <c>new Random()</c>; they now read <see cref="Shared"/> as well, which draws from the same uniform
    /// distribution and is also safe to use from several threads at once.)</para>
    ///
    /// <para><b>Why it exists:</b> goldens (recorded server output, LandmarkEmulator.Tests/Golden/README.md) must match
    /// on every run, so a test that records output containing a roll seeds this source first
    /// (LandmarkEmulator.Tests/Support/Determinism.cs, through the test seam in <c>GameRandom.TestSeams.cs</c>); the
    /// same seed then gives the same rolls in the same order.</para>
    ///
    /// <para><b>Not routed here:</b> security randomness (session keys, sign-in and CSRF tokens, SRP: they stay on
    /// <see cref="System.Security.Cryptography.RandomNumberGenerator"/>), and the generators that are already seeded from
    /// stable values (<c>new Random(StableHash.Combine(...))</c> for trees, plants, camps, daily goals ...), which give the
    /// same numbers on every run already.</para>
    /// </summary>
    public static partial class GameRandom
    {
        // Null in production (the default): Shared is then Random.Shared.
        private static Random seeded;

        /// <summary>The generator game code draws from: <see cref="Random.Shared"/>, or the test's seeded one.</summary>
        public static Random Shared => seeded ?? Random.Shared;
    }
}

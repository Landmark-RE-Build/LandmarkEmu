namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// The switches that make a test's server output the same on every run (docs/refactor-plan.md, step 1a-det), so
    /// goldens of it can match: the clock (<see cref="UseManualClock"/>), and continuations of the server's timers on
    /// the test's own thread (<see cref="Inline"/>), and the random numbers (<see cref="Seed"/>). <see cref="FakeWorld"/>'s deterministic mode uses them; a test
    /// that does not use FakeWorld can call them directly, but must put things back in a <c>finally</c>
    /// (<see cref="UseSystemClock"/>), because the switches are process-wide statics.
    ///
    /// <para>The server side of each switch is a test seam in the product code that is null / off in production:
    /// <c>GameClock.SourceForTests</c> (Shared/GameClock.TestSeams.cs) and <c>GameRandom.SeededForTests</c>
    /// (Shared/GameRandom.TestSeams.cs).</para>
    /// </summary>
    internal static class Determinism
    {
        /// <summary>
        /// Installs a new <see cref="ManualClock"/> as the game's clock and returns it. Until <see cref="UseSystemClock"/>
        /// every routed clock reading of the server comes from it.
        /// </summary>
        public static ManualClock UseManualClock(DateTime? utcStart = null, long tickStart = ManualClock.DefaultTicks)
        {
            var clock = new ManualClock(utcStart, tickStart);
            GameClock.SourceForTests = clock;
            return clock;
        }

        /// <summary>The installed manual clock, or null when the game reads the system clock.</summary>
        public static ManualClock Clock => GameClock.SourceForTests as ManualClock;

        /// <summary>Puts the system clock back (the production default).</summary>
        public static void UseSystemClock() => GameClock.SourceForTests = null;

        /// <summary>
        /// Seeds the game's random numbers (<see cref="GameRandom.Shared"/>): from now on every roll comes from a
        /// <see cref="SeededRandom"/> with this seed, so a run repeats the same rolls in the same order.
        /// </summary>
        public static SeededRandom Seed(int seed)
        {
            var random = new SeededRandom(seed);
            GameRandom.SeededForTests = random;
            return random;
        }

        /// <summary>Puts <see cref="Random.Shared"/> back behind <see cref="GameRandom.Shared"/> (the production default).</summary>
        public static void Unseed() => GameRandom.SeededForTests = null;

        /// <summary>
        /// Runs <paramref name="action"/> on the calling thread as a task of an <see cref="InlineScheduler"/>: server
        /// timers it starts (<c>GameClock.Delay(ms).ContinueWith(...)</c>) then continue on that scheduler, which the
        /// manual clock's <see cref="ManualClock.Advance(TimeSpan)"/> runs after completing them. Needs the manual
        /// clock (<see cref="UseManualClock"/>); the scheduler stays attached to it for later advances.
        /// </summary>
        public static void Inline(Action action)
        {
            ManualClock clock = Clock ?? throw new InvalidOperationException("Determinism.Inline needs the manual clock (UseManualClock).");
            clock.Scheduler ??= new InlineScheduler();
            clock.Scheduler.Run(action);
        }
    }
}

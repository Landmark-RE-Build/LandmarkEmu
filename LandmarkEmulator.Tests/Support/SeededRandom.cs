namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// A seeded, thread-safe random number generator: the test stand-in for <see cref="Random.Shared"/> behind
    /// <see cref="GameRandom.Shared"/> (docs/refactor-plan.md, step 1a-det). The same seed gives the same numbers in the
    /// same order on every run and every machine (it wraps <c>new Random(seed)</c>, whose seeded sequence .NET keeps
    /// stable), so output that contains a roll can be recorded as a golden.
    ///
    /// <para>Thread-safe like <see cref="Random.Shared"/> (each call takes a lock), because game code may draw from it on
    /// a background task while the test thread draws too; the order of such concurrent draws is of course not fixed, so
    /// a deterministic test keeps its work on one thread (see <see cref="Determinism.Inline"/>).</para>
    /// </summary>
    internal sealed class SeededRandom : Random
    {
        private readonly Random inner;
        private readonly object gate = new();

        public SeededRandom(int seed)
        {
            Seed = seed;
            inner = new Random(seed);
        }

        /// <summary>The seed it was made with.</summary>
        public int Seed { get; }

        public override int Next() { lock (gate) return inner.Next(); }
        public override int Next(int maxValue) { lock (gate) return inner.Next(maxValue); }
        public override int Next(int minValue, int maxValue) { lock (gate) return inner.Next(minValue, maxValue); }
        public override long NextInt64() { lock (gate) return inner.NextInt64(); }
        public override long NextInt64(long maxValue) { lock (gate) return inner.NextInt64(maxValue); }
        public override long NextInt64(long minValue, long maxValue) { lock (gate) return inner.NextInt64(minValue, maxValue); }
        public override float NextSingle() { lock (gate) return inner.NextSingle(); }
        public override double NextDouble() { lock (gate) return inner.NextDouble(); }
        public override void NextBytes(byte[] buffer) { lock (gate) inner.NextBytes(buffer); }
        public override void NextBytes(Span<byte> buffer) { lock (gate) inner.NextBytes(buffer); }
        protected override double Sample() { lock (gate) return inner.NextDouble(); }
    }
}

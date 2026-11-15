namespace LandmarkEmulator.WorldServer.Game.Operations
{
    /// <summary>
    /// The server's network clock, shared by every client through Synchronization.
    /// </summary>
    public static class ServerClock
    {
        private static readonly Stopwatch clock = Stopwatch.StartNew();

        /// <summary>
        /// Milliseconds since the server started. Clients stamp movement with the low 32 bits, so this wraps after
        /// ~49 days of uptime. Read through <see cref="GameClock"/>: in production that is exactly this stopwatch's
        /// elapsed time; under a test clock it is the test clock's millisecond counter (docs/refactor-plan.md, 1a-det).
        /// </summary>
        public static ulong Milliseconds => (ulong)GameClock.ElapsedMilliseconds(clock);
    }
}

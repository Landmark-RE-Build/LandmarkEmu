namespace LandmarkEmulator.Shared
{
    /// <summary>
    /// The one time source of the game and network code (docs/refactor-plan.md, Part 1 step 1a-det). Every place
    /// whose reading of the clock can change what a client is sent, or what a tick does, asks this class instead of
    /// <see cref="DateTime.UtcNow"/>, <see cref="Environment.TickCount64"/>, <see cref="Stopwatch.GetTimestamp"/> or
    /// <see cref="Task.Delay(int)"/> directly.
    ///
    /// <para><b>In production nothing changes.</b> No <see cref="Source"/> is installed (the field is null), and every
    /// member returns exactly what the call it replaced returned: <see cref="UtcNow"/> is
    /// <see cref="DateTime.UtcNow"/>, <see cref="TickCount64"/> is <see cref="Environment.TickCount64"/>,
    /// <see cref="Delay(int)"/> is <see cref="Task.Delay(int)"/>, and so on. The only extra work is one read of a static
    /// field and a branch the JIT predicts, so the hot paths that read the clock per voxel stay as cheap as before.</para>
    ///
    /// <para><b>Why it exists:</b> the rework proves "no behaviour change" with goldens, recorded server output that
    /// a later build must reproduce byte for byte (LandmarkEmulator.Tests/Golden/README.md). Output that contains the
    /// time (cooldowns, timers, server-time fields, stream holds, sequence numbers that follow the clock) is different
    /// on every run, so a golden of it could never match. Tests install a manual clock instead
    /// (LandmarkEmulator.Tests/Support/ManualClock.cs, through the test seam in
    /// <c>GameClock.TestSeams.cs</c>): it starts at a fixed date and only moves when the test advances it.</para>
    ///
    /// <para><b>What is not routed here</b> (on purpose; the list is in docs/refactor-plan.md): timestamps that only go
    /// into log lines or log / dump file names, log throttles, durations measured with a <see cref="Stopwatch"/> object
    /// for a log line, the world thread's own loop timing (<see cref="ThreadManager"/>'s stopwatch, the
    /// <c>lastTick</c> it hands to the tick), real-time waits that pair with <see cref="Thread.Sleep(int)"/> (the
    /// shutdown wait, the watchdog: they must see real time pass), and timeouts that guard a database or web call.
    /// Security randomness and anything outside the game and network code are not affected either.</para>
    ///
    /// <para><b>Measured timings that do read it.</b> Some durations go through <see cref="GetTimestamp"/> although they
    /// only measure: the world server's per-system and whole-tick times for the admin monitor (HostedService's tick:
    /// <c>Run</c> and <c>tickStarted</c>, then <c>AdminMonitor.RecordSystem</c> / <c>RecordTick</c>, which also reads
    /// it for its reporting window) and TerrainLod's per-copy build time (<c>BuildTicks</c>, inside a refresh whose
    /// total is a <see cref="Stopwatch"/>). In production that is <see cref="Stopwatch.GetTimestamp"/> as before;
    /// under a manual clock these durations are zero unless the test advances the clock in between.</para>
    /// </summary>
    public static partial class GameClock
    {
        /// <summary>
        /// A replacement time source, for tests only. All of its members describe one moment, so they agree with each
        /// other: the wall clock (<see cref="UtcNow"/>) and the monotonic counters (<see cref="TickCount64"/>,
        /// <see cref="GetTimestamp"/>, <see cref="ElapsedMilliseconds"/>) move together when the source moves.
        /// </summary>
        internal abstract class Source
        {
            /// <summary>Stands for <see cref="DateTime.UtcNow"/>.</summary>
            public abstract DateTime UtcNow { get; }

            /// <summary>Stands for <see cref="DateTime.Now"/> (a manual source has no time zone: it is the UTC time).</summary>
            public abstract DateTime Now { get; }

            /// <summary>Stands for <see cref="Environment.TickCount64"/> (milliseconds, monotonic).</summary>
            public abstract long TickCount64 { get; }

            /// <summary>Stands for <see cref="Stopwatch.GetTimestamp"/> (in <see cref="Stopwatch.Frequency"/> units).</summary>
            public abstract long GetTimestamp();

            /// <summary>Stands for <see cref="Task.Delay(TimeSpan)"/>: completes when the source's time reaches it.</summary>
            public abstract Task Delay(TimeSpan delay);
        }

        // Null in production (the default): every member then calls the system clock it replaced.
        private static Source source;

        /// <summary>The current UTC time: <see cref="DateTime.UtcNow"/>.</summary>
        public static DateTime UtcNow => source == null ? DateTime.UtcNow : source.UtcNow;

        /// <summary>The current local time: <see cref="DateTime.Now"/>.</summary>
        public static DateTime Now => source == null ? DateTime.Now : source.Now;

        /// <summary>The current UTC time as an offset: <see cref="DateTimeOffset.UtcNow"/>.</summary>
        public static DateTimeOffset UtcNowOffset => source == null ? DateTimeOffset.UtcNow : new DateTimeOffset(source.UtcNow);

        /// <summary>
        /// A local time (a database's <c>current_timestamp()</c> column, read as the server's local time) as a moment:
        /// <c>new DateTimeOffset(local)</c>, i.e. with the machine's time-zone offset at that time.
        ///
        /// <para>Why it is here: the offset depends on the machine's time zone, so a golden that holds such a value
        /// (SendSelf's creation date) would differ between a machine in Sydney and one on UTC. Under a test source the
        /// local time is taken as UTC (offset zero), in line with <see cref="Now"/>, which a manual source also gives as
        /// the UTC time. In production nothing changes: no source is installed and the result is exactly
        /// <c>new DateTimeOffset(local)</c>.</para>
        /// </summary>
        public static DateTimeOffset FromLocalTime(DateTime local)
            => source == null ? new DateTimeOffset(local) : new DateTimeOffset(local.Ticks, TimeSpan.Zero);

        /// <summary>Milliseconds since the machine started: <see cref="Environment.TickCount64"/>.</summary>
        public static long TickCount64 => source == null ? Environment.TickCount64 : source.TickCount64;

        /// <summary>The low 32 bits of the millisecond counter: <see cref="Environment.TickCount"/>.</summary>
        public static int TickCount => source == null ? Environment.TickCount : unchecked((int)source.TickCount64);

        /// <summary>The high-resolution counter: <see cref="Stopwatch.GetTimestamp"/>.</summary>
        public static long GetTimestamp() => source == null ? Stopwatch.GetTimestamp() : source.GetTimestamp();

        /// <summary>
        /// The elapsed milliseconds of a stopwatch the caller started once at its own start-up and never restarts
        /// (<c>ServerClock</c>'s server clock): <see cref="Stopwatch.ElapsedMilliseconds"/>. Under a test source it is
        /// that source's <see cref="Source.TickCount64"/>, the one monotonic counter every routed reading shares.
        /// </summary>
        public static long ElapsedMilliseconds(Stopwatch sinceStart) => source == null ? sinceStart.ElapsedMilliseconds : source.TickCount64;

        /// <summary>A timer task: <see cref="Task.Delay(int)"/>. Under a test source it completes when the test advances the clock past it.</summary>
        public static Task Delay(int milliseconds) => source == null ? Task.Delay(milliseconds) : source.Delay(TimeSpan.FromMilliseconds(milliseconds));

        /// <summary>A timer task: <see cref="Task.Delay(TimeSpan)"/>. Under a test source it completes when the test advances the clock past it.</summary>
        public static Task Delay(TimeSpan delay) => source == null ? Task.Delay(delay) : source.Delay(delay);
    }
}

namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// A clock that only moves when the test moves it: the test time source of <see cref="GameClock"/>
    /// (docs/refactor-plan.md, step 1a-det). Installed with <see cref="Determinism.UseManualClock"/> (FakeWorld's
    /// deterministic mode does it), so every reading the game and network code makes (cooldowns, timers, server-time
    /// fields, stream holds, <c>ServerClock</c>) is the same on every run, and a golden of that output can match.
    ///
    /// <para><b>One moment, two views.</b> The wall clock (<see cref="UtcNow"/>) starts at <see cref="DefaultStart"/>
    /// (or what the test asks for); the monotonic millisecond counter (<see cref="TickCount64"/>, which also feeds
    /// <c>GetTimestamp</c> and <c>ServerClock.Milliseconds</c>) starts at <see cref="DefaultTicks"/>. <see cref="Advance"/>
    /// moves both by the same amount. Local time is the UTC time (no time zone, so a run on another machine reads the
    /// same).</para>
    ///
    /// <para><b>Timers.</b> <c>GameClock.Delay</c> under this clock returns a task that completes when
    /// <see cref="Advance"/> reaches its due time, in due order (ties in the order they were started). An <c>await</c>
    /// on it continues inside <see cref="Advance"/>, on the test's thread. A <c>ContinueWith</c> continuation (most of the
    /// server's timers) is handed to its task scheduler: under <see cref="Determinism.Inline"/> that is
    /// <see cref="InlineScheduler"/>, which <see cref="Advance"/> runs right after completing the timers, so the
    /// continuation's packets are queued before <see cref="Advance"/> returns. Outside <see cref="Determinism.Inline"/>
    /// the continuation runs on the thread pool, as in production, and the test would have to wait for it.</para>
    ///
    /// <para>Thread-safe: game code may read it from background tasks while the test advances it.</para>
    /// </summary>
    internal sealed class ManualClock : GameClock.Source
    {
        /// <summary>The wall-clock start when the test names none: a fixed, arbitrary UTC date.</summary>
        public static readonly DateTime DefaultStart = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        /// <summary>The monotonic counter's start (ms) when the test names none: well past 0, like a machine that has run a while.</summary>
        public const long DefaultTicks = 1_000_000;

        private readonly object gate = new();
        private readonly DateTime start;
        private readonly long startTicks;
        private long elapsedTicks;   // 100 ns units since the start, the same unit as TimeSpan
        private long nextOrder;
        private readonly List<(long Due, long Order, TaskCompletionSource Done)> timers = new();

        public ManualClock(DateTime? utcStart = null, long tickStart = DefaultTicks)
        {
            start = DateTime.SpecifyKind(utcStart ?? DefaultStart, DateTimeKind.Utc);
            startTicks = tickStart;
        }

        /// <summary>The scheduler <see cref="Advance"/> pumps after completing timers (set by <see cref="Determinism.Inline"/>).</summary>
        public InlineScheduler Scheduler { get; set; }

        /// <summary>How far the clock has been advanced since it was made.</summary>
        public TimeSpan Elapsed
        {
            get { lock (gate) return new TimeSpan(elapsedTicks); }
        }

        public override DateTime UtcNow
        {
            get { lock (gate) return start.AddTicks(elapsedTicks); }
        }

        public override DateTime Now => DateTime.SpecifyKind(UtcNow, DateTimeKind.Local);

        public override long TickCount64
        {
            get { lock (gate) return startTicks + elapsedTicks / TimeSpan.TicksPerMillisecond; }
        }

        /// <summary>The millisecond counter in <see cref="Stopwatch.Frequency"/> units, so code that divides by the frequency reads milliseconds.</summary>
        public override long GetTimestamp()
        {
            lock (gate)
                return (long)((Int128)(startTicks * TimeSpan.TicksPerMillisecond + elapsedTicks) * Stopwatch.Frequency / TimeSpan.TicksPerSecond);
        }

        /// <summary>Timers waiting for <see cref="Advance"/>.</summary>
        public int PendingTimers
        {
            get { lock (gate) return timers.Count; }
        }

        public override Task Delay(TimeSpan delay)
        {
            // The same argument rules as Task.Delay: -1 ms waits for ever, other negative values throw, 0 is done.
            if (delay == Timeout.InfiniteTimeSpan)
                return new TaskCompletionSource().Task;
            ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);
            if (delay == TimeSpan.Zero)
                return Task.CompletedTask;
            var done = new TaskCompletionSource();
            lock (gate)
                timers.Add((elapsedTicks + delay.Ticks, nextOrder++, done));
            return done.Task;
        }

        /// <summary>Moves the clock forward by <paramref name="milliseconds"/> (see <see cref="Advance(TimeSpan)"/>).</summary>
        public void Advance(int milliseconds) => Advance(TimeSpan.FromMilliseconds(milliseconds));

        /// <summary>
        /// Moves the clock forward. Timers fall due one at a time, in due order: the clock stands at each timer's due
        /// time while it completes (so its continuation reads the time it was meant to run at), then at the end. After
        /// each timer the <see cref="Scheduler"/> (if any) runs what the timer's continuations queued.
        /// </summary>
        public void Advance(TimeSpan by)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(by, TimeSpan.Zero);
            long target;
            lock (gate)
                target = elapsedTicks + by.Ticks;
            while (true)
            {
                TaskCompletionSource due = null;
                lock (gate)
                {
                    int next = -1;
                    for (int i = 0; i < timers.Count; i++)
                        if (timers[i].Due <= target && (next < 0 || timers[i].Due < timers[next].Due
                            || timers[i].Due == timers[next].Due && timers[i].Order < timers[next].Order))
                            next = i;
                    if (next >= 0)
                    {
                        elapsedTicks = Math.Max(elapsedTicks, timers[next].Due);
                        due = timers[next].Done;
                        timers.RemoveAt(next);
                    }
                    else
                        elapsedTicks = target;
                }
                if (due == null)
                    break;
                due.SetResult();
                Scheduler?.RunPending();
            }
            Scheduler?.RunPending();
        }
    }

    /// <summary>
    /// A task scheduler that runs nothing by itself: tasks queued to it wait until <see cref="RunPending"/> runs them,
    /// one after another, on the calling thread. <see cref="Determinism.Inline"/> runs a piece of test code as a task
    /// on it, which makes it <see cref="TaskScheduler.Current"/> for that code; the server's
    /// <c>GameClock.Delay(ms).ContinueWith(...)</c> timers started there then continue on it too, instead of on the
    /// thread pool, so a test sees their packets at a known point (after <see cref="ManualClock.Advance"/>).
    /// </summary>
    internal sealed class InlineScheduler : TaskScheduler
    {
        private readonly Queue<Task> queue = new();

        protected override void QueueTask(Task task)
        {
            lock (queue)
                queue.Enqueue(task);
        }

        // Inline execution is what RunSynchronously and ExecuteSynchronously continuations ask for: allowed (same thread).
        protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued) => TryExecuteTask(task);

        protected override IEnumerable<Task> GetScheduledTasks()
        {
            lock (queue)
                return queue.ToArray();
        }

        /// <summary>How many tasks wait for <see cref="RunPending"/>.</summary>
        public int Pending
        {
            get { lock (queue) return queue.Count; }
        }

        /// <summary>Runs every queued task, including the ones they queue, in order, until the queue is empty.</summary>
        public void RunPending()
        {
            while (true)
            {
                Task next;
                lock (queue)
                {
                    if (queue.Count == 0)
                        return;
                    next = queue.Dequeue();
                }
                TryExecuteTask(next);
            }
        }

        /// <summary>Runs <paramref name="action"/> as a task on this scheduler, on the calling thread, then what it queued.</summary>
        public void Run(Action action)
        {
            var task = new Task(action);
            task.RunSynchronously(this);
            RunPending();
            task.GetAwaiter().GetResult();   // rethrows the action's exception as itself
        }
    }
}

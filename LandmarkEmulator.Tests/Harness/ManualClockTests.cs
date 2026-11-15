namespace LandmarkEmulator.Tests.Harness
{
    /// <summary>
    /// Self-tests of the game clock seam (Shared/GameClock.cs) and the test clock (<see cref="ManualClock"/>): the
    /// production default reads the system clock, a manual clock is fixed until advanced, every routed reading agrees
    /// with it, and the server's timers fall due inside <see cref="ManualClock.Advance(TimeSpan)"/> in due order. Every
    /// test puts the system clock back, whatever happens.
    /// </summary>
    public sealed class ManualClockTests : IDisposable
    {
        public void Dispose() => Determinism.UseSystemClock();

        [Fact]
        public void WithoutATestSource_TheGameClock_IsTheSystemClock()
        {
            Determinism.UseSystemClock();
            Assert.Null(GameClock.SourceForTests);
            DateTime before = DateTime.UtcNow;
            DateTime read = GameClock.UtcNow;
            DateTime after = DateTime.UtcNow;
            Assert.True(before <= read && read <= after, $"{read:O} is not between {before:O} and {after:O}");
            Assert.Equal(DateTimeKind.Utc, read.Kind);
            Assert.Equal(DateTimeKind.Local, GameClock.Now.Kind);

            long t0 = Environment.TickCount64, tick = GameClock.TickCount64, t1 = Environment.TickCount64;
            Assert.True(t0 <= tick && tick <= t1, $"{tick} is not between {t0} and {t1}");
            long s0 = Stopwatch.GetTimestamp(), stamp = GameClock.GetTimestamp(), s1 = Stopwatch.GetTimestamp();
            Assert.True(s0 <= stamp && stamp <= s1, $"{stamp} is not between {s0} and {s1}");

            var watch = Stopwatch.StartNew();
            Assert.InRange(GameClock.ElapsedMilliseconds(watch), 0L, watch.ElapsedMilliseconds);
            Assert.True(GameClock.Delay(0).IsCompleted, "Task.Delay(0) is complete at once");
        }

        /// <summary>
        /// GameClock.FromLocalTime (SendSelf's creation date): without a test source exactly <c>new DateTimeOffset(local)</c>
        /// (the machine's time zone, as before the seam); under a manual clock the local time read as UTC, so the value is
        /// the same on every machine. Dates in winter and in summer of both hemispheres, so a daylight-saving offset of
        /// the machine running the tests is covered too.
        /// </summary>
        [Fact]
        public void FromLocalTime_IsTheMachinesZone_WithoutATestSource_AndUtcUnderAManualClock()
        {
            DateTime[] samples =
            {
                new(2016, 1, 15, 3, 4, 5, DateTimeKind.Local), new(2016, 7, 15, 23, 59, 59, DateTimeKind.Local),
                new(2026, 11, 12, 12, 0, 0, DateTimeKind.Local), new(2001, 3, 25, 2, 30, 0, DateTimeKind.Unspecified),
            };
            Determinism.UseSystemClock();
            foreach (DateTime local in samples)
            {
                DateTimeOffset expected = new DateTimeOffset(local);
                DateTimeOffset read = GameClock.FromLocalTime(local);
                Assert.Equal(expected, read);
                Assert.Equal(expected.Offset, read.Offset);
            }
            Determinism.UseManualClock();
            foreach (DateTime local in samples)
            {
                DateTimeOffset read = GameClock.FromLocalTime(local);
                Assert.Equal(TimeSpan.Zero, read.Offset);
                Assert.Equal(local.Ticks, read.UtcTicks);
            }
        }

        [Fact]
        public void AManualClock_StandsStill_AndEveryReadingAgrees()
        {
            ManualClock clock = Determinism.UseManualClock();
            Assert.Equal(ManualClock.DefaultStart, GameClock.UtcNow);
            Assert.Equal(ManualClock.DefaultStart, GameClock.UtcNowOffset.UtcDateTime);
            Assert.Equal(ManualClock.DefaultTicks, GameClock.TickCount64);
            Assert.Equal((int)ManualClock.DefaultTicks, GameClock.TickCount);
            Assert.Equal(ManualClock.DefaultTicks, GameClock.GetTimestamp() * 1000 / Stopwatch.Frequency);
            Assert.Equal((ulong)ManualClock.DefaultTicks, ServerClock.Milliseconds);
            Thread.Sleep(20);
            Assert.Equal(ManualClock.DefaultStart, GameClock.UtcNow, "real time passing does not move it");

            clock.Advance(TimeSpan.FromMilliseconds(1500.5));
            Assert.Equal(ManualClock.DefaultStart.AddMilliseconds(1500.5), GameClock.UtcNow);
            Assert.Equal(ManualClock.DefaultTicks + 1500, GameClock.TickCount64);
            Assert.Equal((ulong)ManualClock.DefaultTicks + 1500, ServerClock.Milliseconds);
            Assert.Equal(DateTime.SpecifyKind(GameClock.UtcNow, DateTimeKind.Local), GameClock.Now);
        }

        [Fact]
        public void Timers_FallDue_InDueOrder_WithTheClockAtTheirDueTime()
        {
            ManualClock clock = Determinism.UseManualClock();
            var fired = new List<(string Name, DateTime At)>();
            async Task After(int ms, string name)
            {
                await GameClock.Delay(ms);
                fired.Add((name, GameClock.UtcNow));
            }
            _ = After(300, "b");
            _ = After(100, "a");
            _ = After(300, "c");   // same due time as b: started later, so after it
            _ = After(5000, "late");
            Assert.Equal(4, clock.PendingTimers);

            clock.Advance(299);
            Assert.Equal(new[] { "a" }, fired.Select(f => f.Name).ToArray());
            clock.Advance(1);
            Assert.Equal(new[] { "a", "b", "c" }, fired.Select(f => f.Name).ToArray());
            Assert.Equal(ManualClock.DefaultStart.AddMilliseconds(100), fired[0].At);
            Assert.Equal(ManualClock.DefaultStart.AddMilliseconds(300), fired[1].At);
            Assert.Equal(1, clock.PendingTimers);
            Assert.True(GameClock.Delay(Timeout.Infinite) is { IsCompleted: false }, "-1 waits for ever");
            Assert.Throws<ArgumentOutOfRangeException>(() => GameClock.Delay(-2));
        }

        [Fact]
        public void UnderInline_ContinueWithTimers_RunInsideAdvance_OnTheTestThread()
        {
            ManualClock clock = Determinism.UseManualClock();
            int testThread = Environment.CurrentManagedThreadId;
            var ran = new List<int>();
            Determinism.Inline(() =>
            {
                // The shape of the server's timers (Emotes, Abilities, Creatures, Kicks ...).
                GameClock.Delay(350).ContinueWith(_ =>
                {
                    ran.Add(Environment.CurrentManagedThreadId);
                    GameClock.Delay(150).ContinueWith(_ => ran.Add(-Environment.CurrentManagedThreadId));
                });
            });
            Assert.Empty(ran);
            clock.Advance(349);
            Assert.Empty(ran);
            clock.Advance(1);
            Assert.Equal(new[] { testThread }, ran.ToArray());
            clock.Advance(150);
            Assert.Equal(new[] { testThread, -testThread }, ran.ToArray(), "a timer started by a timer continues inline too");
        }
    }
}

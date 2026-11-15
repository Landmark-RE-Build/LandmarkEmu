namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// A character that logged in again before its old session left (review 2026-10-18b #4): what the old session is
    /// still owed goes to the new one.
    /// </summary>
    public class RelogRuleTests : IDisposable
    {
        private const uint Plank = 30;
        private readonly FakeWorld world = new();

        public RelogRuleTests() => world.Define(new ItemDefinitionManager.ItemDefinition { Id = Plank, MaxStack = 100 });

        public void Dispose() => world.Dispose();

        /// <summary>Queues a craft for the session, due in the future (Crafting's private job list).</summary>
        private static void QueueCraft(WorldSession session, uint item, uint perCraft, uint count)
        {
            Type jobType = Private.Nested(typeof(Crafting), "Job");
            object job = Activator.CreateInstance(jobType, nonPublic: true)!;
            void Set(string name, object value)
            {
                PropertyInfo property = jobType.GetProperty(name)!;
                property.GetSetMethod(true)!.Invoke(job, new[] { Private.As(property.PropertyType, value) });
            }
            Set("Session", session);
            Set("Recipe", new RecipesRow { Id = 9001, ItemDefinitionId = item, ItemCount = perCraft });
            Set("Count", count);
            Set("Done", DateTime.UtcNow.AddMinutes(5));
            ((IList)Private.Field(typeof(Crafting), "jobs")).Add(job);
        }

        [Fact]
        public void CraftAtLogout_GoesToTheReplacingSession()
        {
            WorldSession old = world.Session(0x7200_0001, "Relogger");
            WorldSession fresh = world.Session(0x7200_0001, "Relogger");
            ZoneSessions.Add(old);
            ZoneSessions.Add(fresh);
            try
            {
                Assert.True(ReferenceEquals(fresh, ZoneSessions.ReplacementOf(old)));
                QueueCraft(old, Plank, 2, 3);
                Crafting.Forget(old.Player);
                Assert.Equal(6u, fresh.Player.Inventory.CountOf(Plank));
                Assert.Equal(0u, old.Player.Inventory.CountOf(Plank));
            }
            finally
            {
                ZoneSessions.Remove(old);
                ZoneSessions.Remove(fresh);
            }
        }

        [Fact]
        public void CraftAtLogout_WithoutReplacement_StaysWithTheSession()
        {
            WorldSession only = world.Session(0x7200_0002, "Leaver");
            ZoneSessions.Add(only);
            try
            {
                Assert.Null(ZoneSessions.ReplacementOf(only));
                QueueCraft(only, Plank, 1, 4);
                Crafting.Forget(only.Player);
                Assert.Equal(4u, only.Player.Inventory.CountOf(Plank));
            }
            finally
            {
                ZoneSessions.Remove(only);
            }
        }
    }
}

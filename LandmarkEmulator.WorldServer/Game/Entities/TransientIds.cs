// The transient-id counter (rewrite step P1a; it was PlayerManager's): one counter for every kind of entity, so no two
// entities in the world share a transient id. PlayerManager.AllocateTransientId forwarded here until step P6; every
// caller draws from here now.
namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public static partial class TransientIds
    {
        private static int next;

        /// <summary>
        /// Transient ids identify an entity in movement packets. 0 is avoided as it reads as "none".
        /// </summary>
        public static uint Next() => (uint)Interlocked.Increment(ref next);
    }
}

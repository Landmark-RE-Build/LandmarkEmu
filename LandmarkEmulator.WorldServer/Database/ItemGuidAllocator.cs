// Where new item guids start (database split: the bags are in the character database, chests and vendors in the world's).

namespace LandmarkEmulator.WorldServer
{
    /// <summary>
    /// The first item guid a world hands out after a start: past the highest item guid in use in its bags (character
    /// database), chests and vendor listings (world database). Worlds that share the character database each take
    /// guids from their own range (world n: n × 2^28 up to the next), so two running worlds never create the same guid.
    /// The ranges stay below 2^32 only for world ids up to 15: world 16 starts at 2^32, and every higher id hands out
    /// guids above it. Whether every place that stores or sends an item guid keeps all 64 bits for those is not checked
    /// yet (an open lead). A world without its own database starts well above character ids instead, so an item guid
    /// can never be mistaken for a character.
    /// </summary>
    public static class ItemGuidAllocator
    {
        /// <summary>Size of each world's item guid range when worlds share the character database.</summary>
        public const ulong Range = 0x10000000ul;

        /// <summary>Where a world without its own database starts.</summary>
        private const ulong SharedStart = 0x1000000ul;

        /// <summary>The guid the world <paramref name="worldId"/> continues from (it hands out the next one up).</summary>
        public static ulong Start(ulong worldId)
        {
            if (Db.World.SeparateWorld)
            {
                ulong low = Range * worldId;
                return Math.Max(MaxItemGuid(low, low + Range), low);
            }
            return Math.Max(MaxItemGuid(0, ulong.MaxValue), SharedStart);
        }

        /// <summary>The highest item guid in use in [low, high): bags first, then chests and vendor listings.</summary>
        private static ulong MaxItemGuid(ulong low, ulong high)
        {
            ulong items = Db.Characters.MaxItemGuid(low, high);
            return Math.Max(items, Db.World.MaxItemGuid(low, high));
        }
    }
}

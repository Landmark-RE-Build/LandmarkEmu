// Every guid range of the entities the server makes, in one table (docs/refactor-plan.md, "The Player entity"; rewrite
// step P1a). The systems keep their own GuidBase constants, now defined as these values, and each still tests a guid
// with the mask it always used (Gathering the whole top byte, the props the top two bytes); the masks here are those
// masks. A player's guid is its character id, and placed props and Landmarks of Landmark take their guids from the
// database or the design: they have no range here (KindOf answers null).
namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public static class EntityGuids
    {
        /// <summary>A range tested on the top byte of the guid.</summary>
        public const ulong TopByte = 0xFF00_0000_0000_0000;
        /// <summary>A range tested on the top two bytes of the guid.</summary>
        public const ulong TopTwoBytes = 0xFFFF_0000_0000_0000;

        /// <summary>
        /// Gathering nodes (trees, plants, decor; Gathering): the base plus the node key. Tested on the whole top byte
        /// (Gathering.IsNode): creature guids (0x50.., caverns 0x51..) share bit 62 with this base.
        /// </summary>
        public const ulong GatherNode = 0x4000_0000_0000_0000;
        /// <summary>Surface, story and siege creatures (Creatures): the base, the region key from bit 8, an index below.</summary>
        public const ulong Creature = 0x5000_0000_0000_0000;
        /// <summary>Cavern creatures (Creatures.Caverns): the base, the cavern's index from bit 8, an index below.</summary>
        public const ulong CavernCreature = 0x5100_0000_0000_0000;
        /// <summary>Pets (Pets): the base plus a counter; top byte 0x52 is used by no other range. No site tests a pet guid
        /// by its mask (the pets are looked up by guid); the mask here is its whole base.</summary>
        public const ulong Pet = 0x5250_0000_0000_0000;
        /// <summary>Spire props (Spire): "SP", the landscape from bit 24 (none at home), the prop's index below.</summary>
        public const ulong Spire = 0x5350_0000_0000_0000;
        /// <summary>The Starter Castle designs (Templates): "ST" + the design's index.</summary>
        public const ulong Starter = 0x5354_0000_0000_0000;
        /// <summary>Loot chests (LootChests): "TC" + the chest's index.</summary>
        public const ulong LootChest = 0x5443_0000_0000_0000;
        /// <summary>Outpost props (Outposts): "TP", the outpost's index from bit 16, the prop below.</summary>
        public const ulong Outpost = 0x5450_0000_0000_0000;
        /// <summary>Graveyard props (Graveyards): "GY", the graveyard's index from bit 8, the prop below.</summary>
        public const ulong Graveyard = 0x4759_0000_0000_0000;
        /// <summary>Warp network crystals (WarpNetwork): "WP", the landscape from bit 16 (none at home), the node below.</summary>
        public const ulong WarpCrystal = 0x5750_0000_0000_0000;

        /// <summary>One guid range: a guid belongs to it when <c>(guid &amp; Mask) == Base</c>.</summary>
        public readonly record struct GuidRange(string Name, EntityKind Kind, ulong Base, ulong Mask)
        {
            public bool Contains(ulong guid) => (guid & Mask) == Base;
        }

        /// <summary>Every range, each with the mask its system tests it with.</summary>
        public static readonly IReadOnlyList<GuidRange> Ranges = new GuidRange[]
        {
            new(nameof(GatherNode), EntityKind.GatherNode, GatherNode, TopByte),
            new(nameof(Creature), EntityKind.Creature, Creature, TopByte),
            new(nameof(CavernCreature), EntityKind.Creature, CavernCreature, TopByte),
            new(nameof(Pet), EntityKind.Pet, Pet, TopTwoBytes),
            new(nameof(Spire), EntityKind.Spire, Spire, TopTwoBytes),
            new(nameof(Starter), EntityKind.Starter, Starter, TopTwoBytes),
            new(nameof(LootChest), EntityKind.LootChest, LootChest, TopTwoBytes),
            new(nameof(Outpost), EntityKind.Outpost, Outpost, TopTwoBytes),
            new(nameof(Graveyard), EntityKind.Graveyard, Graveyard, TopTwoBytes),
            new(nameof(WarpCrystal), EntityKind.WarpNode, WarpCrystal, TopTwoBytes),
        };

        /// <summary>The kind whose range holds the guid, or null (a player, a placed prop, a guid of no range).</summary>
        public static EntityKind? KindOf(ulong guid)
        {
            foreach (GuidRange range in Ranges)
                if (range.Contains(guid))
                    return range.Kind;
            return null;
        }

        public static bool IsGatherNode(ulong guid) => (guid & TopByte) == GatherNode;
        /// <summary>A surface or cavern creature.</summary>
        public static bool IsCreature(ulong guid) => (guid & TopByte) == Creature || (guid & TopByte) == CavernCreature;
        public static bool IsPet(ulong guid) => (guid & TopTwoBytes) == Pet;
        public static bool IsSpire(ulong guid) => (guid & TopTwoBytes) == Spire;
        public static bool IsStarter(ulong guid) => (guid & TopTwoBytes) == Starter;
        public static bool IsLootChest(ulong guid) => (guid & TopTwoBytes) == LootChest;
        public static bool IsOutpost(ulong guid) => (guid & TopTwoBytes) == Outpost;
        public static bool IsGraveyard(ulong guid) => (guid & TopTwoBytes) == Graveyard;
        public static bool IsWarpCrystal(ulong guid) => (guid & TopTwoBytes) == WarpCrystal;
    }
}

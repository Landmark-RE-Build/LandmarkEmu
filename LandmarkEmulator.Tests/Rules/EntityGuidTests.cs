// The entity skeleton of rewrite step P1a (docs/refactor-plan.md, "The Player entity"): the guid ranges, the one
// transient-id counter, the shared remove packet and the remote frame offset.
namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Pins every guid range of <see cref="EntityGuids"/> (base and the mask its system tests it with), proves that no two
    /// ranges overlap under their masks, and that the helpers moved in step P1a still give what the old code gave.
    /// </summary>
    public class EntityGuidTests
    {
        /// <summary>Every range as the systems used it before step P1a: name, kind, base, mask.</summary>
        private static readonly (string Name, EntityKind Kind, ulong Base, ulong Mask)[] Expected =
        {
            ("GatherNode", EntityKind.GatherNode, 0x4000_0000_0000_0000, 0xFF00_0000_0000_0000),
            ("Creature", EntityKind.Creature, 0x5000_0000_0000_0000, 0xFF00_0000_0000_0000),
            ("CavernCreature", EntityKind.Creature, 0x5100_0000_0000_0000, 0xFF00_0000_0000_0000),
            ("Pet", EntityKind.Pet, 0x5250_0000_0000_0000, 0xFFFF_0000_0000_0000),
            ("Spire", EntityKind.Spire, 0x5350_0000_0000_0000, 0xFFFF_0000_0000_0000),
            ("Starter", EntityKind.Starter, 0x5354_0000_0000_0000, 0xFFFF_0000_0000_0000),
            ("LootChest", EntityKind.LootChest, 0x5443_0000_0000_0000, 0xFFFF_0000_0000_0000),
            ("Outpost", EntityKind.Outpost, 0x5450_0000_0000_0000, 0xFFFF_0000_0000_0000),
            ("Graveyard", EntityKind.Graveyard, 0x4759_0000_0000_0000, 0xFFFF_0000_0000_0000),
            ("WarpCrystal", EntityKind.WarpNode, 0x5750_0000_0000_0000, 0xFFFF_0000_0000_0000),
        };

        [Fact]
        public void EveryRange_HasTheValueAndMaskOfItsSystem()
        {
            Assert.Equal(
                string.Join("\n", Expected.Select(e => $"{e.Name} {e.Kind} {e.Base:X16} {e.Mask:X16}")),
                string.Join("\n", EntityGuids.Ranges.Select(r => $"{r.Name} {r.Kind} {r.Base:X16} {r.Mask:X16}")));
            // The named constants are the table's values (the systems' GuidBase constants are defined as them).
            Assert.Equal(0x4000_0000_0000_0000ul, EntityGuids.GatherNode);
            Assert.Equal(0x5000_0000_0000_0000ul, EntityGuids.Creature);
            Assert.Equal(0x5100_0000_0000_0000ul, EntityGuids.CavernCreature);
            Assert.Equal(0x5250_0000_0000_0000ul, EntityGuids.Pet);
            Assert.Equal(0x5350_0000_0000_0000ul, EntityGuids.Spire);
            Assert.Equal(0x5354_0000_0000_0000ul, EntityGuids.Starter);
            Assert.Equal(0x5443_0000_0000_0000ul, EntityGuids.LootChest);
            Assert.Equal(0x5450_0000_0000_0000ul, EntityGuids.Outpost);
            Assert.Equal(0x4759_0000_0000_0000ul, EntityGuids.Graveyard);
            Assert.Equal(0x5750_0000_0000_0000ul, EntityGuids.WarpCrystal);
        }

        [Fact]
        public void NoTwoRanges_OverlapUnderTheirMasks()
        {
            foreach (EntityGuids.GuidRange range in EntityGuids.Ranges)
                Assert.Equal(0ul, range.Base & ~range.Mask, $"{range.Name}: the base has no bits outside its mask");
            foreach (EntityGuids.GuidRange a in EntityGuids.Ranges)
                foreach (EntityGuids.GuidRange b in EntityGuids.Ranges.Where(b => b.Name != a.Name))
                {
                    // A guid of a has a's base under a's mask; it could also be in b only if the bases agree on every
                    // bit both masks test.
                    ulong both = a.Mask & b.Mask;
                    Assert.True((a.Base & both) != (b.Base & both), $"{a.Name} and {b.Name} overlap under their masks");
                }
        }

        [Fact]
        public void TheKnownBit62Overlap_IsResolvedByTheWholeTopByte()
        {
            // Gathering's note: creature guids (0x50.., caverns 0x51..) share bit 62 with the node base 0x40...
            Assert.True((EntityGuids.Creature & EntityGuids.GatherNode) != 0);
            Assert.True((EntityGuids.CavernCreature & EntityGuids.GatherNode) != 0);
            foreach (ulong guid in new ulong[] { 0x4000_0000_0000_1234, 0x5000_0000_0000_1234, 0x5100_0000_0000_1234, 0x4759_0000_0000_0100 })
                Assert.Equal(Gathering.IsNode(guid), EntityGuids.IsGatherNode(guid), $"{guid:X16}");
            Assert.False(EntityGuids.IsGatherNode(0x5000_0000_0000_1234));
            Assert.False(EntityGuids.IsGatherNode(0x5100_0000_0000_1234));
        }

        [Fact]
        public void KindOf_FindsEachRange_AndNoneForAPlayerGuid()
        {
            foreach (EntityGuids.GuidRange range in EntityGuids.Ranges)
            {
                Assert.Equal<EntityKind?>(range.Kind, EntityGuids.KindOf(range.Base | 0x0000_0012_3456), range.Name);
                Assert.True(range.Contains(range.Base | 1), range.Name);
            }
            Assert.Equal<EntityKind?>(null, EntityGuids.KindOf(0x7300_0201));   // a character id
            Assert.Equal<EntityKind?>(null, EntityGuids.KindOf(42));
            Assert.Equal<EntityKind?>(null, EntityGuids.KindOf(0x7000_0000_0000_0001));   // a mail attachment's item guid
        }

        [Fact]
        public void TheIsHelpers_TestWhatTheSystemsTest()
        {
            ulong[] samples = { 0x5354_0000_0000_0003, 0x5350_0000_0000_0003, 0x5443_0000_0000_0007, 0x5450_0001_0000_0002,
                0x4759_0000_0000_0201, 0x5750_0000_0000_0004, 0x5250_0000_0000_0009, 0x5000_0000_0012_3401, 0x5100_0000_0000_0101 };
            foreach (ulong guid in samples)
            {
                Assert.Equal(Templates.IsStarter(guid), EntityGuids.IsStarter(guid), $"{guid:X16}");
                Assert.Equal(Gathering.IsNode(guid), EntityGuids.IsGatherNode(guid), $"{guid:X16}");
            }
            Assert.True(EntityGuids.IsStarter(0x5354_0000_0000_0003));
            Assert.True(EntityGuids.IsSpire(0x5350_0000_0000_0003));
            Assert.True(EntityGuids.IsLootChest(0x5443_0000_0000_0007));
            Assert.True(EntityGuids.IsOutpost(0x5450_0001_0000_0002));
            Assert.True(EntityGuids.IsGraveyard(0x4759_0000_0000_0201));
            Assert.True(EntityGuids.IsWarpCrystal(0x5750_0000_0000_0004));
            Assert.True(EntityGuids.IsPet(0x5250_0000_0000_0009));
            Assert.True(EntityGuids.IsCreature(0x5000_0000_0012_3401));
            Assert.True(EntityGuids.IsCreature(0x5100_0000_0000_0101));
            Assert.False(EntityGuids.IsCreature(0x5250_0000_0000_0009));
            Assert.False(EntityGuids.IsSpire(0x5354_0000_0000_0003));
            Assert.False(EntityGuids.IsOutpost(0x5443_0000_0000_0007));
        }

        [Fact]
        public void TransientIds_AreOneCounter_ForEveryCaller()
        {
            // The props, creatures, nodes and every other entity draw from TransientIds.Next (PlayerManager's forwarder went
            // in rewrite step P6); a player draws from it as its session is made.
            using var world = new FakeWorld();
            uint a = TransientIds.Next();
            Player player = world.Player(0x7300_0000_0000_0001, "Counted");
            uint c = TransientIds.Next();
            Assert.Equal(a + 1, player.TransientId);
            Assert.Equal(a + 2, c);
            WorldReset.ResetAll();
            Assert.Equal(1u, TransientIds.Next());
            Assert.Equal(2u, TransientIds.Next());
            WorldReset.ResetAll();
        }

        [Fact]
        public void EntityPacketsRemove_IsThePacketTheSitesBuild()
        {
            const ulong guid = 0x5443_0000_0000_0007;
            Assert.Equal(Convert.ToHexString(Wire.Write(new PlayerUpdateRemovePlayer { Guid = guid })),
                Convert.ToHexString(Wire.Write(EntityPackets.Remove(guid))));
            Assert.Equal("00000700000000004354", Convert.ToHexString(Wire.Write(EntityPackets.Remove(guid))));
        }

        [Fact]
        public void TheRemoteFrameOffset_IsOneValue()
        {
            Assert.Equal(new Vector3(2558400f, 2000f, 2556450f), WorldFrame.RemoteOffset);
            Assert.Equal(WorldFrame.RemoteOffset, WorldFrame.RemoteOffset);
            var local = new Vector3(12.5f, 1010f, -40f);
            Assert.Equal(local + WorldFrame.RemoteOffset, WorldFrame.ToRemote(local));
            Assert.Equal(local, WorldFrame.ToLocal(WorldFrame.ToRemote(local)));
        }
    }
}

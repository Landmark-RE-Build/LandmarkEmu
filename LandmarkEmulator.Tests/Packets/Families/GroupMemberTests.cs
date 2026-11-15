// GroupMemberTests.cs: the Groups family's member record (GroupMember, rewrite Phase 4, lane L1a): its bytes read back
// to the same bytes, and the location offset it reports is where the social service's HideLocation / MarkLinkdead
// (SocialServer GroupService) edit the record.

namespace LandmarkEmulator.Tests.Packets
{
    public sealed class GroupMemberTests
    {
        private static GroupMember Sample() => new()
        {
            Player = GroupPlayer.Of(0x7D50_0001, "Ana", 0),
            ZoneNameText = 1234,
            Instance = 7,
            WorldNameText = 560912,
            Position = new System.Numerics.Vector3(1.5f, -2f, 300.25f),
            KnockedOut = true,
            Resources =
            {
                new GroupMemberResource { Type = GroupMemberResource.Health, Current = 90, Max = 100 },
                new GroupMemberResource { Type = GroupMemberResource.Energy, Current = 400, Max = 456 },
            },
        };

        [Fact]
        public void TheRecord_ReadsBackToTheSameBytes()
        {
            byte[] bytes = Sample().ToBytes(out _);
            var reader = new GamePacketReader(bytes);
            var read = new GroupMember();
            read.Read(reader);
            Assert.Equal(0u, reader.BytesRemaining);
            Assert.Equal(bytes, read.ToBytes(out _));
            Assert.Equal(7u, read.Instance);
            Assert.Equal(2, read.Resources.Count);
            Assert.True(read.Unknown8);
            Assert.Equal(1u, read.World);
        }

        [Fact]
        public void TheLocationOffset_IsTheWorldField()
        {
            GroupMember member = Sample();
            byte[] bytes = member.ToBytes(out int offset);
            // The player block (guid, a name block {3 × u32, "Ana", ""}, kind), 8 × u32, two bools, u32, then the u64 link id.
            Assert.Equal(8 + (12 + 4 + 3 + 4) + 1 + 8 * 4 + 2 + 4 + 8, offset);
            Assert.Equal(1u, BitConverter.ToUInt32(bytes, offset));
            Assert.Equal(member.Position.X, BitConverter.ToSingle(bytes, offset + GroupService.LocationPositionOffset));

            byte[] hidden = GroupService.HideLocation(bytes, offset);
            var reader = new GamePacketReader(hidden);
            var read = new GroupMember();
            read.Read(reader);
            Assert.Equal(0u, read.World);
            Assert.Equal(System.Numerics.Vector3.Zero, read.Position);
            Assert.Equal(member.ZoneNameText, read.ZoneNameText);

            reader = new GamePacketReader(GroupService.MarkLinkdead(bytes, offset));
            read = new GroupMember();
            read.Read(reader);
            Assert.Equal(1ul, read.LinkId);
        }

        [Fact]
        public void TheRecord_WrittenInsideAMessage_ReportsItsOwnOffset()
        {
            // The offset counts from the record's first byte, wherever the writer stands.
            var writer = new GamePacketWriter();
            writer.Write(0xAABBCCDDu);
            new GroupMember().Write(writer);
            byte[] alone = new GroupMember().ToBytes(out int offset);
            Assert.Equal(alone, writer.ToArray().Skip(4).ToArray());
            Assert.True(offset > 0);
        }
    }
}

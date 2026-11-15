// TargetGoldenTests.cs: the request and send-site goldens of the Target family (TargetBase 0xB5, u16 sub, both
// directions), recorded on the code before the family got its models (rewrite Phase 4 lane L9, commit A of the
// per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/Target/</c> (the L9 slice, files <c>L9-*</c>):
    /// <list type="bullet">
    ///   <item><c>L9-World-Request-&lt;case&gt;.hex</c>: what the player is sent for each TargetBase request fed through the
    ///     receive path (<see cref="Targeting"/>): RequestSetTarget (sub 2 {u64 target, u32 slot}) → SetTarget 6 {u64, u32,
    ///     bool}, for a kept slot, a slot past the kept ones, a body too short and one too long; RequestRemoveTarget (3
    ///     {u32 slot}) → RemoveTarget 7 {u32, bool}, after a set, for an empty slot, a short body; RequestRemoveAllTargets
    ///     (4), an unhandled sub and an empty body (no sub).</item>
    ///   <item>The typed entry <see cref="Targeting.RequestSetTarget"/> (rewrite Phase 5 wave D1, for lane L10's sub 2
    ///     model) sends what the fed RequestSetTarget does: the same <c>L9-World-Request-SetTarget*</c> files.</item>
    ///   <item><c>L9-World-HarvestSlot.hex</c>: the SetTarget the gathering nodes send for the harvest slot (lane L5's
    ///     site, Gathering.Health.cs, on the <see cref="TargetSetTarget"/> model since rewrite Phase 5 wave D1): the u16
    ///     sub and the model's body, as a session sends it and as the model writes it.</item>
    /// </list>
    /// </summary>
    public sealed class TargetGoldenTests
    {
        private const ulong Guid = 0x7D90_0201;
        private const ulong Other = 0x7D90_0202;

        private static byte[] Packet(params byte[] subAndBody) => ZoneWire.Of(ZoneMessageOpcode.TargetBase, subAndBody);

        private static byte[] Sub(ushort sub, Action<GamePacketWriter> body = null)
            => BitConverter.GetBytes(sub).Concat(body == null ? Array.Empty<byte>() : Wire.Write(body)).ToArray();

        private static byte[] SetTarget(ulong target, uint slot) => Sub(2, w => { w.Write(target); w.Write(slot); });

        public static IEnumerable<object[]> Requests => new[]
        {
            "SetTarget", "SetTargetHighSlot", "SetTargetShort", "SetTargetLong", "RemoveTarget", "RemoveTargetEmpty",
            "RemoveTargetShort", "RemoveAll", "Unknown", "Empty",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Aimer");
            void Unchecked(byte[] wire) => FakeWorld.FeedUnchecked(player, wire);
            switch (name)
            {
                case "SetTarget": FakeWorld.Feed(player, Packet(SetTarget(Other, 3))); break;
                case "SetTargetHighSlot": FakeWorld.Feed(player, Packet(SetTarget(Other, 20))); break;
                case "SetTargetShort": Unchecked(Packet(Sub(2, w => w.Write(Other)))); break;
                case "SetTargetLong": Unchecked(Packet(Sub(2, w => { w.Write(Other); w.Write(8u); w.Write(0xABCDu); }))); break;
                case "RemoveTarget":
                    FakeWorld.Feed(player, Packet(SetTarget(Other, 3)));
                    FakeWorld.Feed(player, Packet(Sub(3, w => w.Write(3u))));
                    break;
                case "RemoveTargetEmpty": FakeWorld.Feed(player, Packet(Sub(3, w => w.Write(8u)))); break;
                case "RemoveTargetShort": Unchecked(Packet(Sub(3, w => w.Write((ushort)3)))); break;
                case "RemoveAll": Unchecked(Packet(Sub(4))); break;
                case "Unknown": Unchecked(Packet(Sub(1, w => w.Write(Other)))); break;
                case "Empty": Unchecked(Packet()); break;
            }
            Golden.MatchPackets($"Packets/Target/L9-World-Request-{name}", FakeWorld.Drain(player),
                "TargetBase 0xB5 fed through the receive path: set, remove, remove all, unhandled, short, long, empty (TargetGoldenTests).");
        }

        public static IEnumerable<object[]> TypedSetTargets => new[]
        {
            new object[] { "SetTarget", 3u }, new object[] { "SetTargetHighSlot", 20u },
        };

        /// <summary>The typed RequestSetTarget sends what the fed sub 2 sends (the fed cases' golden files).</summary>
        [Theory]
        [MemberData(nameof(TypedSetTargets))]
        public void Typed_RequestSetTarget_MatchesTheFedGolden(string name, uint slot)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Aimer");
            Targeting.RequestSetTarget(player.Player, Other, slot);
            Golden.MatchPackets($"Packets/Target/L9-World-Request-{name}", FakeWorld.Drain(player),
                "TargetBase 0xB5 fed through the receive path: set, remove, remove all, unhandled, short, long, empty (TargetGoldenTests).");
        }

        /// <summary>
        /// The harvest slot's SetTarget as a session sends the model the gathering nodes send (Gathering.Health.cs, lane
        /// L5's site): the queued packet's u16 sub and body (<see cref="FakeWorld.Outgoing"/>).
        /// </summary>
        [Fact]
        public void World_HarvestSlot_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Aimer");
            player.Send(new TargetSetTarget { Target = Other, Slot = Gathering.HarvestTargetSlot });
            Golden.Match("Packets/Target/L9-World-HarvestSlot", FakeWorld.Outgoing(player).Single(p => p.Opcode == ZoneMessageOpcode.TargetBase).Body,
                "TargetBase SetTarget {u16 6, u64 target, u32 slot, bool ok} as the gathering nodes write it (Gathering.Health.cs; TargetGoldenTests).");
        }

        /// <summary>
        /// The model the gathering nodes' harvest slot sends (Gathering.Health.cs, lane L5's site): the sub and the model's
        /// body written directly (the same golden file).
        /// </summary>
        [Fact]
        public void Model_HarvestSlot_IsTheGatheringBody()
            => Golden.Match("Packets/Target/L9-World-HarvestSlot",
                BitConverter.GetBytes((ushort)TargetSub.SetTarget).Concat(Wire.Write(new TargetSetTarget { Target = Other, Slot = Gathering.HarvestTargetSlot })).ToArray(),
                "TargetBase SetTarget {u16 6, u64 target, u32 slot, bool ok} as the gathering nodes write it (Gathering.Health.cs; TargetGoldenTests).");
    }
}

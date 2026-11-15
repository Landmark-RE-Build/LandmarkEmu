// SiteInGamePurchaseTests.cs: the InGamePurchase 0x45 subs of the Sites module, PointOfNeedRequest 0x47 and
// ModifyScreenshots 0x4A (rewrite Phase 5 wave D1, lane L2), fed through the receive path to their models and handlers
// (Network/Handlers/Sites/InGamePurchaseSitesHandler.cs). The family's fallback routed them by hand before; the
// well-formed cases are pinned by Packets/Economy/InGamePurchaseGoldenTests (Screenshots, PointOfNeedOther) and the
// malformed ones by the family's sub sweep.
namespace LandmarkEmulator.Tests.Packets
{
    public sealed class SiteInGamePurchaseTests
    {
        private const ulong Guid = 0x7D80_0451;

        /// <summary>A PointOfNeedRequest body cut to <paramref name="length"/> bytes: {u32 type, u8 flag, u32 days, u64, u64}.</summary>
        private static byte[] PointOfNeed(uint type, uint days, int length)
            => Wire.Write(w => { w.Write(type); w.Write((byte)1); w.Write(days); w.Write(5ul); w.Write(6ul); }).Take(length).ToArray();

        /// <summary>
        /// Feeds a PointOfNeedRequest body with the commerce back end replaced by a recorder; gives what the player was sent
        /// and what the back end was handed.
        /// </summary>
        private static (List<byte[]> Packets, List<string> Commerce) FeedPointOfNeed(byte[] body)
        {
            using var state = new DefinitionsStaticState(typeof(Claims));
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Guid, "Builder");
            ICommerceService before = WorldChannelServices.Commerce;
            var commerce = DispatchProxy.Create<ICommerceService, RecordingCommerce>();
            WorldChannelServices.Commerce = commerce;
            try
            {
                FakeWorld.FeedUnchecked(player, ZoneWire.Of<InGamePurchasePointOfNeedRequest>(body));
                return (FakeWorld.Drain(player), ((RecordingCommerce)(object)commerce).Calls);
            }
            finally
            {
                WorldChannelServices.Commerce = before;
            }
        }

        /// <summary>Upkeep (type 1, at least 9 bytes) is the zone's: the packets of Claims.PayUpkeep, nothing to commerce.</summary>
        [Theory]
        [InlineData(9)]
        [InlineData(17)]
        [InlineData(25)]
        public void PointOfNeed_Upkeep_PaysUpkeep(int length)
        {
            (List<byte[]> packets, List<string> commerce) = FeedPointOfNeed(PointOfNeed(1, 3, length));
            Assert.Empty(commerce);

            List<byte[]> direct;
            using (new DefinitionsStaticState(typeof(Claims)))
            using (var world = new FakeWorld(deterministic: true))
            using (PlayerGoldenDatabase.Use())
            {
                WorldSession player = world.Session(Guid, "Builder");
                Claims.PayUpkeep(player.Player, 3);
                direct = FakeWorld.Drain(player);
            }
            Assert.NotEmpty(direct);
            Assert.Equal(direct.Select(Wire.Show), packets.Select(Wire.Show));
        }

        /// <summary>Every other request, and upkeep too short for its days, goes to commerce as the client sent it.</summary>
        [Theory]
        [InlineData(0u, 25)]
        [InlineData(2u, 9)]
        [InlineData(1u, 8)]
        [InlineData(1u, 0)]
        public void PointOfNeed_Other_GoesToCommerceAsSent(uint type, int length)
        {
            byte[] body = PointOfNeed(type, 3, length);
            (List<byte[]> packets, List<string> commerce) = FeedPointOfNeed(body);
            Assert.Empty(packets);
            Assert.Equal(new List<string> { $"InGamePurchaseRequest 0x47 {Wire.Show(body)}" }, commerce);
        }

        /// <summary>ModifyScreenshots always gets the 0x46 reply: site 0 when the body ends before the site.</summary>
        [Theory]
        [InlineData(0, 0ul)]
        [InlineData(12, 0ul)]
        [InlineData(16, 4242ul)]
        [InlineData(28, 4242ul)]
        public void ModifyScreenshots_AlwaysAnswers(int length, ulong site)
        {
            using var state = new DefinitionsStaticState(typeof(Claims));
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession player = world.Session(Guid, "Builder");
            byte[] body = Wire.Write(w => { w.Write(1u); w.Write(0u); w.Write(4242ul); w.Write(9ul); w.Write(0u); }).Take(length).ToArray();
            FakeWorld.FeedUnchecked(player, ZoneWire.Of<InGamePurchaseModifyScreenshots>(body));
            byte[] reply = Wire.Write(w => { w.Write((ushort)0x45); w.Write((ushort)0x46); w.Write(site); w.Write(0ul); w.Write((byte)0); });
            Assert.Equal(new[] { Wire.Show(reply) }, FakeWorld.Drain(player).Select(Wire.Show));
        }

        /// <summary>A commerce back end that writes down the requests the world hands it as they came.</summary>
        public class RecordingCommerce : DispatchProxy
        {
            public List<string> Calls { get; } = new();

            protected override object Invoke(MethodInfo targetMethod, object[] args)
            {
                if (targetMethod.Name == nameof(ICommerceService.InGamePurchaseRequest) && args[1] is SubMessage message)
                    Calls.Add($"{targetMethod.Name} 0x{message.Sub:X2} {Wire.Show(message.Body.ToArray())}");
                else
                    Calls.Add(targetMethod.Name);
                Type r = targetMethod.ReturnType;
                return r == typeof(void) ? null : r.IsValueType ? Activator.CreateInstance(r) : null;
            }
        }
    }
}

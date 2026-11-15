// WorldEntry (rewrite step P3f, docs/refactor-plan.md "The Player entity"): the login packets a zone connect queues
// ahead of the item definitions list and SendSelf, in their order. The bytes are in the login goldens
// (Golden/Player/LoginBurst, Golden/Player/SendSelf/*-ZoneConnectOrder); this pins the sequence of the moved method
// itself, so a later step that changes one of its data sources (S5) or turns a body into a model (W3.2) keeps it.
using static LandmarkEmulator.Tests.Support.PlayerGoldenWorld;

namespace LandmarkEmulator.Tests.Rules
{
    public sealed class WorldEntryTests : IDisposable
    {
        public void Dispose() => FakeWorld.Reset();

        /// <summary>The order WorldSession.OnCharacterLogin queued these in before step P3f moved them to WorldEntry.</summary>
        private static readonly ZoneMessageOpcode[] LoginSequence =
        {
            ZoneMessageOpcode.SendZoneDetails,
            ZoneMessageOpcode.InitializationParameters,
            ZoneMessageOpcode.ClientGameSettings,
            ZoneMessageOpcode.ReferenceDataItemClassDefinitions,
            ZoneMessageOpcode.ReferenceDataItemCategoryDefinitions,
            ZoneMessageOpcode.ReferenceDataProfileDefinitions,
            ZoneMessageOpcode.SkillBase,
        };

        [Fact]
        public void SendLoginPackets_QueuesTheLoginSequence_InOrder()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession session = world.Connect(Alpha);
            session.CharacterForTests = Character(Alpha);   // what Player.Load sets first

            WorldEntry.SendLoginPackets(session.Player);

            Assert.Equal(LoginSequence, FakeWorld.Outgoing(session).Select(p => p.Opcode).ToArray());
        }

        [Fact]
        public void TheLogin_QueuesTheSequenceFirst_AndSendSelfLast()
        {
            using var world = new PlayerGoldenWorld();
            WorldSession session = world.Connect(Alpha);

            session.OnCharacterLogin(Character(Alpha));

            List<ZoneMessageOpcode> queued = FakeWorld.Outgoing(session).Select(p => p.Opcode).ToList();
            Assert.Equal(LoginSequence, queued.Take(LoginSequence.Length).ToArray());
            Assert.Equal(ZoneMessageOpcode.SendSelfToClient, queued[^1]);
            Assert.Equal(1, queued.Count(o => o == ZoneMessageOpcode.SendSelfToClient));
        }
    }
}

using LandmarkEmulator.AuthServer.Network.Message;

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Every [*MessageHandler] method is registered by its message manager for each protocol version it names
    /// (MessageHandlers.Methods / Compile, refactor 2026-10-29). Fresh manager instances, so the singletons stay untouched.
    /// </summary>
    public class MessageManagerRegistrationTests
    {
        private static T Fresh<T>() where T : class
        {
            var manager = (T)Activator.CreateInstance(typeof(T), nonPublic: true)!;
            typeof(T).GetMethod("Initialise")!.Invoke(manager, null);
            return manager;
        }

        private static IEnumerable<(MethodInfo Method, TAttribute Attribute)> Handlers<TAttribute>(Assembly assembly) where TAttribute : Attribute
            => assembly.GetTypes().SelectMany(t => t.GetMethods().Where(m => m.DeclaringType == t))
                .Select(m => (m, m.GetCustomAttribute<TAttribute>())).Where(p => p.Item2 != null);

        [Fact]
        public void Zone_EveryHandlerIsRegistered()
        {
            var manager = Fresh<ZoneMessageManager>();
            var handlers = Handlers<ZoneMessageHandlerAttribute>(typeof(ZoneMessageManager).Assembly).ToList();
            Assert.NotEmpty(handlers);
            foreach ((MethodInfo method, ZoneMessageHandlerAttribute attribute) in handlers)
                if (attribute.IsLegacy())
                    Assert.True(manager.GetZoneMessageHandler(attribute.Opcode, ClientProtocol.LandmarkClientProtocol_709) != null,
                        $"{method.DeclaringType!.Name}.{method.Name} ({attribute.Opcode})");
                else
                    // The new form (rewrite step W0.7): bound by its model's type in the zone dispatcher.
                    Assert.True(manager.Dispatcher.HandledModels.Contains(method.GetParameters()[^1].ParameterType),
                        $"{method.DeclaringType!.Name}.{method.Name} ({method.GetParameters()[^1].ParameterType.Name})");
        }

        [Fact]
        public void Gateway_EveryHandlerIsRegistered()
        {
            var manager = Fresh<GatewayMessageManager>();
            var handlers = Handlers<GatewayMessageHandlerAttribute>(typeof(GatewayMessageManager).Assembly).ToList();
            Assert.NotEmpty(handlers);
            foreach ((MethodInfo method, GatewayMessageHandlerAttribute attribute) in handlers)
                if (attribute.ProtocolVersion.HasFlag(ProtocolVersion.ExternalGatewayApi_3))
                    Assert.True(manager.GetGatewayMessageHandler(attribute.Opcode, ProtocolVersion.ExternalGatewayApi_3) != null,
                        $"{method.DeclaringType!.Name}.{method.Name} ({attribute.Opcode})");
        }

        [Fact]
        public void Auth_EveryHandlerIsRegistered()
        {
            var manager = Fresh<AuthMessageManager>();
            var handlers = Handlers<AuthMessageHandlerAttribute>(typeof(AuthMessageManager).Assembly).ToList();
            Assert.NotEmpty(handlers);
            foreach ((MethodInfo method, AuthMessageHandlerAttribute attribute) in handlers)
                foreach (ProtocolVersion version in new[] { ProtocolVersion.LoginUdp_9, ProtocolVersion.LoginUdp_10 })
                    if (attribute.ProtocolVersion.HasFlag(version))
                        Assert.True(manager.GetGameMessageHandler(attribute.Opcode, version) != null,
                            $"{method.DeclaringType!.Name}.{method.Name} ({attribute.Opcode}, {version})");
        }

        [Fact]
        public void Protocol_EveryHandlerIsRegistered()
        {
            var manager = Fresh<MessageManager>();
            var handlers = Handlers<ProtocolMessageHandlerAttribute>(typeof(MessageManager).Assembly).ToList();
            Assert.NotEmpty(handlers);
            foreach ((MethodInfo method, ProtocolMessageHandlerAttribute attribute) in handlers)
                Assert.True(manager.GetProtocolMessageHandler(attribute.Opcode) != null,
                    $"{method.DeclaringType!.Name}.{method.Name} ({attribute.Opcode})");
        }
    }
}

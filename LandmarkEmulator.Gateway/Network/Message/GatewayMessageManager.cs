using LandmarkEmulator.Shared;
using NLog;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;

namespace LandmarkEmulator.Gateway.Network.Message
{
    public delegate void GatewayMessageHandlerDelegate(NetworkSession session, IReadable message);

    public class GatewayMessageManager : Singleton<GatewayMessageManager>
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        private delegate IReadable MessageFactoryDelegate();

        private ImmutableDictionary<GatewayMessageOpcode, MessageFactoryDelegate> clientMessageFactories;
        private ImmutableDictionary<Type, GatewayMessageOpcode> serverMessageOpcodes;

        private Dictionary<ProtocolVersion, ImmutableDictionary<GatewayMessageOpcode, GatewayMessageHandlerDelegate>> clientMessageHandlers = new();

        public void Initialise()
        {
            InitialiseGameMessages();
            InitialiseGameMessageHandlers(ProtocolVersion.ExternalGatewayApi_3);
            log.Info($"Initialised {clientMessageHandlers.Values.Sum(x => x.Count)} Gateway message handler(s).");
        }

        private void InitialiseGameMessages()
        {
            var messageFactories = new Dictionary<GatewayMessageOpcode, MessageFactoryDelegate>();
            var messageOpcodes = new Dictionary<Type, GatewayMessageOpcode>();

            foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
            {
                GatewayMessageAttribute attribute = type.GetCustomAttribute<GatewayMessageAttribute>();
                if (attribute == null)
                    continue;

                if (typeof(IReadable).IsAssignableFrom(type) && !attribute.ServerOnly)
                    messageFactories.Add(attribute.Opcode, MessageHandlers.Factory<MessageFactoryDelegate>(type));
                messageOpcodes.Add(type, attribute.Opcode);
            }

            clientMessageFactories = messageFactories.ToImmutableDictionary();
            serverMessageOpcodes = messageOpcodes.ToImmutableDictionary();
            //log.Info($"Initialised {clientMessageFactories.Count} Gateway message {(clientMessageFactories.Count == 1 ? "factory" : "factories")}.");
            log.Info($"Initialised {serverMessageOpcodes.Count} Gateway message(s).");
        }

        private void InitialiseGameMessageHandlers(ProtocolVersion version)
        {
            var messageHandlers = new Dictionary<GatewayMessageOpcode, GatewayMessageHandlerDelegate>();

            foreach ((MethodInfo method, GatewayMessageHandlerAttribute attribute)
                in MessageHandlers.Methods<GatewayMessageHandlerAttribute>(Assembly.GetExecutingAssembly().GetTypes()))
                if (attribute.ProtocolVersion.HasFlag(version))
                    messageHandlers.Add(attribute.Opcode,
                        MessageHandlers.Compile<GatewayMessageHandlerDelegate>(method, typeof(NetworkSession), typeof(IReadable)));

            clientMessageHandlers.Add(version, messageHandlers.ToImmutableDictionary());
        }

        public bool GetOpcode(IWritable message, out GatewayMessageOpcode opcode)
            => serverMessageOpcodes.TryGetValue(message.GetType(), out opcode);

        public IReadable GetGatewayMessage(GatewayMessageOpcode opcode, ProtocolVersion version)
        {
            return clientMessageFactories.TryGetValue(opcode, out MessageFactoryDelegate factory)
                ? factory.Invoke() : null;
        }

        public GatewayMessageHandlerDelegate GetGatewayMessageHandler(GatewayMessageOpcode opcode, ProtocolVersion version)
        {
            if (clientMessageHandlers.TryGetValue(version, out var dict))
                return dict.TryGetValue(opcode, out GatewayMessageHandlerDelegate handler)
                ? handler : null;

            return null;
        }
    }
}

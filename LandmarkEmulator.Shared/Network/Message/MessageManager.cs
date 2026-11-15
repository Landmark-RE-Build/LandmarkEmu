using System.Collections.Immutable;

namespace LandmarkEmulator.Shared.Network.Message
{
    public delegate void MessageHandlerDelegate(NetworkSession session, IProtocol message);

    public class MessageManager : Singleton<MessageManager>
    {
        private readonly ILogger log = LogManager.GetCurrentClassLogger();

        private delegate IProtocol MessageFactoryDelegate();

        private ImmutableDictionary<ProtocolMessageOpcode, MessageFactoryDelegate> protocolMessagefactories;
        private ImmutableDictionary<ProtocolMessageOpcode, MessageHandlerDelegate> protocolMessageHandlers;
        private ImmutableDictionary<Type, (ProtocolMessageOpcode, bool)> protocolMessageOpcodes;

        public void Initialise()
        {
            InitialiseProtocolMessages();
            InitialiseProtocolMessageHandlers();
        }

        private void InitialiseProtocolMessages()
        {
            var messageFactories = new Dictionary<ProtocolMessageOpcode, MessageFactoryDelegate>();
            var messageOpcodes   = new Dictionary<Type, (ProtocolMessageOpcode, bool)>();

            foreach (Type type in Assembly.GetExecutingAssembly().GetTypes()
                .Concat(Assembly.GetEntryAssembly().GetTypes()))
            {
                ProtocolMessageAttribute attribute = type.GetCustomAttribute<ProtocolMessageAttribute>();
                if (attribute == null)
                    continue;

                if (typeof(IProtocol).IsAssignableFrom(type))
                    messageFactories.Add(attribute.Opcode, MessageHandlers.Factory<MessageFactoryDelegate>(type));
                messageOpcodes.Add(type, (attribute.Opcode, attribute.UseEncryption));
            }

            protocolMessagefactories = messageFactories.ToImmutableDictionary();
            protocolMessageOpcodes   = messageOpcodes.ToImmutableDictionary();
            log.Info($"Initialised {protocolMessagefactories.Count} protocol message {(protocolMessagefactories.Count == 1 ? "factory" : "factories")}.");
            log.Info($"Initialised {protocolMessageOpcodes.Count} protocol message(s).");
        }

        private void InitialiseProtocolMessageHandlers()
        {
            var messageHandlers = new Dictionary<ProtocolMessageOpcode, MessageHandlerDelegate>();

            foreach ((MethodInfo method, ProtocolMessageHandlerAttribute attribute)
                in MessageHandlers.Methods<ProtocolMessageHandlerAttribute>(Assembly.GetExecutingAssembly().GetTypes().Concat(Assembly.GetEntryAssembly().GetTypes())))
                messageHandlers.Add(attribute.Opcode,
                    MessageHandlers.Compile<MessageHandlerDelegate>(method, typeof(NetworkSession), typeof(IProtocol)));

            protocolMessageHandlers = messageHandlers.ToImmutableDictionary();
            log.Info($"Initialised {protocolMessageHandlers.Count} protocol message handler(s).");
        }

        public bool GetOpcodeData(IProtocol message, out (ProtocolMessageOpcode, bool) opcode)
            => protocolMessageOpcodes.TryGetValue(message.GetType(), out opcode);

        public IProtocol GetProtocolMessage(ProtocolMessageOpcode opcode)
        {
            return protocolMessagefactories.TryGetValue(opcode, out MessageFactoryDelegate factory)
                ? factory.Invoke() : null;
        }

        public MessageHandlerDelegate GetProtocolMessageHandler(ProtocolMessageOpcode opcode)
        {
            return protocolMessageHandlers.TryGetValue(opcode, out MessageHandlerDelegate handler)
                ? handler : null;
        }
    }
}

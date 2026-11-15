namespace LandmarkEmulator.AuthServer.Network.Message
{
    public delegate void AuthMessageHandlerDelegate(NetworkSession session, IReadable message);

    public class AuthMessageManager : Singleton<AuthMessageManager>
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        private delegate IReadable MessageFactoryDelegate();

        private ImmutableDictionary<AuthMessageOpcode, MessageFactoryDelegate> clientMessageFactoriesLogin9;
        private ImmutableDictionary<AuthMessageOpcode, MessageFactoryDelegate> clientMessageFactoriesLogin10;
        private ImmutableDictionary<Type, AuthMessageOpcode> serverMessageOpcodes;

        private Dictionary<ProtocolVersion, ImmutableDictionary<AuthMessageOpcode, AuthMessageHandlerDelegate>> clientMessageHandlers = new();

        public void Initialise()
        {
            InitialiseGameMessages();
            InitialiseGameMessageHandlers(ProtocolVersion.LoginUdp_9);
            InitialiseGameMessageHandlers(ProtocolVersion.LoginUdp_10);
            log.Info($"Initialised {clientMessageHandlers.Values.Sum(x => x.Count)} Auth message handler(s).");
        }

        private void InitialiseGameMessages()
        {
            var messageFactories9 = new Dictionary<AuthMessageOpcode, MessageFactoryDelegate>();
            var messageFactories10 = new Dictionary<AuthMessageOpcode, MessageFactoryDelegate>();
            var messageOpcodes = new Dictionary<Type, AuthMessageOpcode>();

            foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
            {
                AuthMessageAttribute attribute = type.GetCustomAttribute<AuthMessageAttribute>();
                if (attribute == null)
                    continue;

                if (typeof(IReadable).IsAssignableFrom(type) && !attribute.ServerOnly)
                {
                    if (attribute.Version.HasFlag(ProtocolVersion.LoginUdp_9))
                        messageFactories9.Add(attribute.Opcode, MessageHandlers.Factory<MessageFactoryDelegate>(type));
                    if (attribute.Version.HasFlag(ProtocolVersion.LoginUdp_10))
                        messageFactories10.Add(attribute.Opcode, MessageHandlers.Factory<MessageFactoryDelegate>(type));
                }
                messageOpcodes.Add(type, attribute.Opcode);
            }

            clientMessageFactoriesLogin9 = messageFactories9.ToImmutableDictionary();
            clientMessageFactoriesLogin10 = messageFactories10.ToImmutableDictionary();
            serverMessageOpcodes = messageOpcodes.ToImmutableDictionary();
            //log.Info($"Initialised {clientMessageFactories.Count} Auth message {(clientMessageFactories.Count == 1 ? "factory" : "factories")}.");
            log.Info($"Initialised {serverMessageOpcodes.Count} Auth message(s).");
        }

        private void InitialiseGameMessageHandlers(ProtocolVersion version)
        {
            var messageHandlers = new Dictionary<AuthMessageOpcode, AuthMessageHandlerDelegate>();

            foreach ((MethodInfo method, AuthMessageHandlerAttribute attribute)
                in MessageHandlers.Methods<AuthMessageHandlerAttribute>(Assembly.GetExecutingAssembly().GetTypes()))
                if (attribute.ProtocolVersion.HasFlag(version))
                    messageHandlers.Add(attribute.Opcode,
                        MessageHandlers.Compile<AuthMessageHandlerDelegate>(method, typeof(NetworkSession), typeof(IReadable)));

            clientMessageHandlers.Add(version, messageHandlers.ToImmutableDictionary());
        }

        public bool GetOpcode(IWritable message, out AuthMessageOpcode opcode)
            => serverMessageOpcodes.TryGetValue(message.GetType(), out opcode);

        public IReadable GetAuthMessage(AuthMessageOpcode opcode, ProtocolVersion version)
        {
            if (version.HasFlag(ProtocolVersion.LoginUdp_10))
                return clientMessageFactoriesLogin10.TryGetValue(opcode, out MessageFactoryDelegate factory11)
                ? factory11.Invoke() : null;

            return clientMessageFactoriesLogin9.TryGetValue(opcode, out MessageFactoryDelegate factory)
                ? factory.Invoke() : null;
        }

        public AuthMessageHandlerDelegate GetGameMessageHandler(AuthMessageOpcode opcode, ProtocolVersion version)
        {
            if (clientMessageHandlers.TryGetValue(version, out var dict))
                return dict.TryGetValue(opcode, out AuthMessageHandlerDelegate handler)
                ? handler : null;

            return null;
        }
    }
}

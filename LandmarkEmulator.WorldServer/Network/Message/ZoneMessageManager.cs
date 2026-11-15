using System.Collections.Immutable;

namespace LandmarkEmulator.WorldServer.Network.Message
{
    public delegate void ZoneMessageHandlerDelegate(WorldSession session, IReadable message);

    public partial class ZoneMessageManager : Singleton<ZoneMessageManager>
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        private ImmutableDictionary<ZoneMessageOpcode, ZoneMessageRegistry.LegacyEntry> clientMessageFactories;
        private ImmutableDictionary<Type, ZoneMessageOpcode> serverMessageOpcodes;

        private Dictionary<ClientProtocol, ImmutableDictionary<ZoneMessageOpcode, ZoneMessageHandlerDelegate>> clientMessageHandlers = new();

        /// <summary>The models of the protocol project, both attribute forms (null until <see cref="Initialise"/>).</summary>
        public ZoneMessageRegistry Registry { get; private set; }

        /// <summary>
        /// The new-form dispatcher (rewrite step W0.4): the models of <see cref="Registry"/> in the new form and this
        /// assembly's bare [ZoneMessageHandler] / [ZoneFamily] handlers. WorldSession asks it first; a packet it does not
        /// take goes on through the legacy table below unchanged. Null until <see cref="Initialise"/>.
        /// </summary>
        public ZoneDispatcher<WorldSession> Dispatcher { get; private set; }

        public void Initialise()
        {
            InitialiseGameMessages();
            InitialiseGameMessageHandlers(ClientProtocol.LandmarkClientProtocol_709);
            log.Info($"Initialised {clientMessageHandlers.Values.Sum(x => x.Count)} Gateway message handler(s).");
        }

        private void InitialiseGameMessages()
        {
            // The models live in LandmarkEmulator.Protocol (rewrite step W0.3); the registry reads both attribute forms
            // (W0.4). This table keeps the legacy form: a factory per opcode for the readable models, every model's opcode
            // for sending. The handlers below stay in this assembly.
            Registry = ZoneMessageRegistry.Default;
            clientMessageFactories = Registry.LegacyFactories.ToImmutableDictionary();
            serverMessageOpcodes = Registry.LegacyOpcodes.ToImmutableDictionary();
            //log.Info($"Initialised {clientMessageFactories.Count} Gateway message {(clientMessageFactories.Count == 1 ? "factory" : "factories")}.");
            log.Info($"Initialised {serverMessageOpcodes.Count} Zone message(s).");
        }

        private void InitialiseGameMessageHandlers(ClientProtocol version)
        {
            var messageHandlers = new Dictionary<ZoneMessageOpcode, ZoneMessageHandlerDelegate>();

            Type[] types = Assembly.GetExecutingAssembly().GetTypes();
            foreach ((MethodInfo method, ZoneMessageHandlerAttribute attribute) in MessageHandlers.Methods<ZoneMessageHandlerAttribute>(types))
                if (attribute.IsLegacy())
                    messageHandlers.Add(attribute.Opcode,
                        MessageHandlers.Compile<ZoneMessageHandlerDelegate>(method, typeof(WorldSession), typeof(IReadable)));

            clientMessageHandlers.Add(version, messageHandlers.ToImmutableDictionary());
            Dispatcher = new ZoneDispatcher<WorldSession>(Registry, types);
        }

        public bool GetOpcode(IWritable message, out ZoneMessageOpcode opcode)
            => serverMessageOpcodes.TryGetValue(message.GetType(), out opcode);

        public IReadable GetZoneMessage(ZoneMessageOpcode opcode, ClientProtocol version)
        {
            return clientMessageFactories.TryGetValue(opcode, out var factory)
                ? factory.Factory.Invoke() : null;
        }

        public ZoneMessageHandlerDelegate GetZoneMessageHandler(ZoneMessageOpcode opcode, ClientProtocol version)
        {
            if (clientMessageHandlers.TryGetValue(version, out var dict))
                return dict.TryGetValue(opcode, out ZoneMessageHandlerDelegate handler)
                ? handler : null;

            return null;
        }

        public bool HasPrependedSize(ZoneMessageOpcode opcode)
        {
            return clientMessageFactories.TryGetValue(opcode, out var factory)
                ? factory.PrependSize : false;
        }
    }
}

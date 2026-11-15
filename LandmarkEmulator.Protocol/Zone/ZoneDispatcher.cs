// The zone dispatcher: the one decode path for client (or server) zone packets, new-form models first, then the legacy
// opcode path unchanged (rewrite steps W0.4 + H1, decision B5 in docs/refactor-plan.md "Packet models").

namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>What <see cref="ZoneDispatcher{TSession}.Decode"/> found.</summary>
    public enum ZoneDispatchOutcome
    {
        /// <summary>Not a new-form packet: the family has no new-form model or class, or this sub has neither a model nor
        /// a fallback. The caller goes on with the legacy opcode path, exactly as before the dispatcher existed.</summary>
        Legacy,
        /// <summary>A new-form model was read; <see cref="ZoneDispatch{TSession}.Run"/> calls its handler.</summary>
        Message,
        /// <summary>No model for the sub; the family's fallback gets the <see cref="SubMessage"/>.</summary>
        Fallback,
        /// <summary>A packet shorter than its family's header, in a family with a [ZoneFamily] class: dropped. (In a
        /// family without one the legacy path still owns everything that is not a new-form model, short packets
        /// included: Legacy.)</summary>
        ShortHeader,
        /// <summary>The model's Read threw: dropped (as the legacy path drops an unreadable packet).</summary>
        Unreadable,
        /// <summary>A model was read but no handler takes it: counted as unanswered.</summary>
        NoHandler,
    }

    /// <summary>One decoded packet and what to do with it.</summary>
    public readonly struct ZoneDispatch<TSession>
    {
        public ZoneDispatchOutcome Outcome { get; init; }
        public ZoneFamily Family { get; init; }
        /// <summary>The sub after mapping (0 for a family without one).</summary>
        public uint Sub { get; init; }
        /// <summary>The model (Message, NoHandler, Unreadable) or the <see cref="SubMessage"/> (Fallback).</summary>
        public object Message { get; init; }
        /// <summary>Bytes the model left unread (Message, NoHandler): logged, never an error, as on the legacy path.</summary>
        public uint TrailingBytes { get; init; }
        /// <summary>What the model's Read threw (Unreadable).</summary>
        public Exception Error { get; init; }
        internal Action<TSession, object> Handler { get; init; }

        /// <summary>Calls the handler (Message) or the fallback (Fallback); anything else does nothing.</summary>
        public void Run(TSession session) => Handler?.Invoke(session, Message);
    }

    /// <summary>
    /// Decodes zone packets for the new-form models and binds their handlers. Built from a <see cref="ZoneMessageRegistry"/>
    /// and the handler types of the process (the world server; later the services the same way):
    /// <list type="bullet">
    ///   <item>bare <c>[ZoneMessageHandler]</c> static methods <c>(TSession, TModel)</c>, bound by the model type, which
    ///   must have a new-form <c>[ZoneMessage]</c>; one handler per model;</item>
    ///   <item><c>[ZoneFamily]</c> classes with at most one <c>[ZoneSubMap]</c> <c>uint (TSession, uint)</c> and one
    ///   <c>[ZoneSubFallback]</c> <c>void (TSession, SubMessage)</c>.</item>
    /// </list>
    /// Decode order (it must not change what the server does for families that have not moved):
    /// <list type="number">
    ///   <item>the u16 base; a family with no new-form model in this direction and no [ZoneFamily] class: Legacy;</item>
    ///   <item>the header in the family's width (<see cref="ZoneFamilies"/>); too short: ShortHeader when the family has a
    ///   [ZoneFamily] class, else Legacy (rewrite step W0.7: while a family still has its legacy model, a packet no model
    ///   could read goes where it always went);</item>
    ///   <item>the sub mapped by the family's [ZoneSubMap], if any;</item>
    ///   <item>a new-form model at (family, sub, direction): read the body (a throw: Unreadable), then its handler (none:
    ///   NoHandler);</item>
    ///   <item>no model: the family's [ZoneSubFallback] with the raw body (Fallback), else Legacy: the legacy opcode codec
    ///   and its SubRequestN model still receive every sub not moved yet.</item>
    /// </list>
    /// Start-up throws on a handler of a type without a new-form model, two handlers of one model, two [ZoneFamily]
    /// classes of one base, a [ZoneFamily] base the table lacks, or a map / fallback with the wrong signature.
    /// <para>
    /// Before any of that the receive path asks the <c>[ZonePreDispatch]</c> handlers (rewrite step H4), one per
    /// <see cref="ZonePreDispatchStage"/>, at the stage's place (<see cref="PreDispatch(ZonePreDispatchStage, TSession,
    /// byte[])"/>): the packets the server takes before reading a model. Start-up throws on two handlers of one stage or
    /// a handler with the wrong signature.
    /// </para>
    /// </summary>
    public sealed class ZoneDispatcher<TSession>
    {
        private readonly ZoneMessageRegistry registry;
        private readonly Dictionary<Type, Action<TSession, object>> handlers = new();
        private readonly Dictionary<ZoneBase, Func<TSession, uint, uint>> maps = new();
        private readonly Dictionary<ZoneBase, Action<TSession, object>> fallbacks = new();
        private readonly HashSet<ZoneBase> familyClasses = new();
        private readonly Func<TSession, byte[], bool>[] rawStages = new Func<TSession, byte[], bool>[(int)ZonePreDispatchStage.BeforeModel - 1];   // stages 1-3
        private Func<TSession, ZoneMessageOpcode, byte[], bool> beforeModel;
        private readonly Dictionary<ZonePreDispatchStage, string> preDispatchNames = new();

        /// <summary>The model types that have a handler.</summary>
        public IReadOnlyCollection<Type> HandledModels => handlers.Keys;

        /// <summary>The families with a [ZoneFamily] handler class.</summary>
        public IReadOnlyCollection<ZoneBase> FamilyClasses => familyClasses;

        /// <summary>The pre-dispatch handler of each stage that has one: <c>Type.Method</c>.</summary>
        public IReadOnlyDictionary<ZonePreDispatchStage, string> PreDispatchHandlers => preDispatchNames;

        public ZoneDispatcher(ZoneMessageRegistry registry, IEnumerable<Type> handlerTypes)
        {
            this.registry = registry;
            foreach (Type type in handlerTypes)
            {
                if (type.GetCustomAttribute<ZoneFamilyAttribute>() is ZoneFamilyAttribute family)
                    AddFamilyClass(type, family.Family);
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    if (method.GetCustomAttribute<ZoneMessageHandlerAttribute>() is ZoneMessageHandlerAttribute attribute && !attribute.IsLegacy())
                        AddHandler(method);
                    if (method.GetCustomAttribute<ZonePreDispatchAttribute>() is ZonePreDispatchAttribute preDispatch)
                        AddPreDispatch(method, preDispatch.Stage);
                }
            }
        }

        private void AddHandler(MethodInfo method)
        {
            ParameterInfo[] parameters = method.GetParameters();
            string name = $"{method.DeclaringType!.FullName}.{method.Name}";
            if (parameters.Length != 2 || !parameters[0].ParameterType.IsAssignableFrom(typeof(TSession)) || method.ReturnType != typeof(void))
                throw new InvalidOperationException($"{name}: a [ZoneMessageHandler] handler is static void ({typeof(TSession).Name}, model)");
            Type model = parameters[1].ParameterType;
            if (!registry.Keys.ContainsKey(model))
                throw new InvalidOperationException($"{name}: {model.Name} has no new-form [ZoneMessage] (family, sub, direction)");
            if (handlers.ContainsKey(model))
                throw new InvalidOperationException($"{name}: {model.Name} already has a handler");
            handlers.Add(model, MessageHandlers.Compile<Action<TSession, object>>(method, typeof(TSession), typeof(object)));
        }

        private void AddFamilyClass(Type type, ZoneBase family)
        {
            if (!registry.Families.ContainsKey(family))
                throw new InvalidOperationException($"{type.FullName}: family 0x{(ushort)family:X} is not in the family table");
            if (!familyClasses.Add(family))
                throw new InvalidOperationException($"{type.FullName}: family {family} has two [ZoneFamily] classes");
            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                string name = $"{type.FullName}.{method.Name}";
                if (method.GetCustomAttribute<ZoneSubMapAttribute>() != null)
                {
                    if (maps.ContainsKey(family))
                        throw new InvalidOperationException($"{name}: family {family} has two [ZoneSubMap] methods");
                    if (method.ReturnType != typeof(uint) || !Takes(method, typeof(uint)))
                        throw new InvalidOperationException($"{name}: a [ZoneSubMap] method is static uint ({typeof(TSession).Name}, uint)");
                    maps.Add(family, method.CreateDelegate<Func<TSession, uint, uint>>());
                }
                if (method.GetCustomAttribute<ZoneSubFallbackAttribute>() != null)
                {
                    if (fallbacks.ContainsKey(family))
                        throw new InvalidOperationException($"{name}: family {family} has two [ZoneSubFallback] methods");
                    if (method.ReturnType != typeof(void) || !Takes(method, typeof(SubMessage)))
                        throw new InvalidOperationException($"{name}: a [ZoneSubFallback] method is static void ({typeof(TSession).Name}, SubMessage)");
                    fallbacks.Add(family, MessageHandlers.Compile<Action<TSession, object>>(method, typeof(TSession), typeof(object)));
                }
            }
        }

        private void AddPreDispatch(MethodInfo method, ZonePreDispatchStage stage)
        {
            string name = $"{method.DeclaringType!.FullName}.{method.Name}";
            if (!Enum.IsDefined(stage))
                throw new InvalidOperationException($"{name}: {stage} is not a pre-dispatch stage");
            if (preDispatchNames.TryGetValue(stage, out string first))
                throw new InvalidOperationException($"{name}: the stage {stage} already has a pre-dispatch handler ({first})");
            ParameterInfo[] p = method.GetParameters();
            if (stage == ZonePreDispatchStage.BeforeModel)
            {
                if (method.ReturnType != typeof(bool) || p.Length != 3 || p[0].ParameterType != typeof(TSession)
                    || p[1].ParameterType != typeof(ZoneMessageOpcode) || p[2].ParameterType != typeof(byte[]))
                    throw new InvalidOperationException($"{name}: a {stage} handler is static bool ({typeof(TSession).Name}, ZoneMessageOpcode, byte[])");
                beforeModel = method.CreateDelegate<Func<TSession, ZoneMessageOpcode, byte[], bool>>();
            }
            else
            {
                if (method.ReturnType != typeof(bool) || !Takes(method, typeof(byte[])))
                    throw new InvalidOperationException($"{name}: a {stage} handler is static bool ({typeof(TSession).Name}, byte[])");
                rawStages[(int)stage - 1] = method.CreateDelegate<Func<TSession, byte[], bool>>();
            }
            preDispatchNames.Add(stage, name);
        }

        /// <summary>
        /// Asks the pre-dispatch handler of <paramref name="stage"/> (not <see cref="ZonePreDispatchStage.BeforeModel"/>)
        /// about <paramref name="packet"/>: true when it took the packet; false when it did not, or the stage has no
        /// handler.
        /// </summary>
        public bool PreDispatch(ZonePreDispatchStage stage, TSession session, byte[] packet)
        {
            int index = (int)stage - 1;   // the raw stages are 1-3 (once per client packet, so no reflection here)
            if ((uint)index >= (uint)rawStages.Length)
                throw new ArgumentOutOfRangeException(nameof(stage), stage, "a stage with a raw packet");
            return rawStages[index]?.Invoke(session, packet) == true;
        }

        /// <summary>Asks the <see cref="ZonePreDispatchStage.BeforeModel"/> handler: true when it took the packet.</summary>
        public bool PreDispatch(TSession session, ZoneMessageOpcode opcode, byte[] body)
            => beforeModel?.Invoke(session, opcode, body) == true;

        private static bool Takes(MethodInfo method, Type second)
        {
            ParameterInfo[] p = method.GetParameters();
            return p.Length == 2 && p[0].ParameterType == typeof(TSession) && p[1].ParameterType == second;
        }

        /// <summary>A family this dispatcher decodes in <paramref name="direction"/> (it has models or a family class).</summary>
        public bool Handles(ZoneBase family, Direction direction)
            => registry.HasModels(family, direction) || familyClasses.Contains(family);

        /// <summary>Decodes one zone packet (header included); see the class summary for the order.</summary>
        public ZoneDispatch<TSession> Decode(TSession session, byte[] packet, Direction direction)
        {
            if (packet.Length < 2)
                return default;
            var familyBase = (ZoneBase)(packet[0] | packet[1] << 8);
            if (!Handles(familyBase, direction) || !registry.Families.TryGetValue(familyBase, out ZoneFamily family))
                return default;
            if (!family.TryReadHeader(packet, out uint wireSub, out uint sequence))
                return familyClasses.Contains(familyBase)
                    ? new ZoneDispatch<TSession> { Outcome = ZoneDispatchOutcome.ShortHeader, Family = family }
                    : default;
            uint sub = maps.TryGetValue(familyBase, out Func<TSession, uint, uint> map) ? map(session, wireSub) : wireSub;
            uint? key = family.Width == SubWidth.None ? null : sub;
            int bodyAt = family.HeaderLength;
            if (registry.TryCreate(familyBase, key, direction, out IReadable message))
            {
                if (message is ZoneMessage zoneMessage)
                    zoneMessage.Source = packet.AsMemory(bodyAt);
                if (message is IZoneSequenced sequenced)
                    sequenced.Sequence = sequence;
                var reader = new GamePacketReader(packet[bodyAt..]);
                try
                {
                    message.Read(reader);
                }
                catch (Exception exception)
                {
                    return new ZoneDispatch<TSession> { Outcome = ZoneDispatchOutcome.Unreadable, Family = family, Sub = sub, Message = message, Error = exception };
                }
                bool handled = handlers.TryGetValue(message.GetType(), out Action<TSession, object> handler);
                return new ZoneDispatch<TSession>
                {
                    Outcome = handled ? ZoneDispatchOutcome.Message : ZoneDispatchOutcome.NoHandler,
                    Family = family, Sub = sub, Message = message, TrailingBytes = reader.BytesRemaining, Handler = handler,
                };
            }
            if (fallbacks.TryGetValue(familyBase, out Action<TSession, object> fallback))
                return new ZoneDispatch<TSession>
                {
                    Outcome = ZoneDispatchOutcome.Fallback, Family = family, Sub = sub, Handler = fallback,
                    Message = new SubMessage { Family = familyBase, Sub = sub, WireSub = wireSub, Sequence = sequence, Body = packet.AsMemory(bodyAt) },
                };
            return default;
        }
    }
}

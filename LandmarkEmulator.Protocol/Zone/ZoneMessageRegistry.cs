// The zone message registry: which model class is which packet, both attribute forms (rewrite step W0.4,
// docs/refactor-plan.md "Packet models"; decision B5: one registry, keyed by direction).

namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>The place of a new-form model: family, sub (null without one) and direction (never Both: it is split).</summary>
    public readonly record struct ZoneMessageKey(ZoneBase Family, uint? Sub, Direction Direction)
    {
        public override string ToString()
            => $"{Family} 0x{(ushort)Family:X}{(Sub is uint s ? $" sub 0x{s:X}" : "")} {Direction}";
    }

    /// <summary>
    /// Maps model classes to their packets, built once from the <c>[ZoneMessage]</c> attributes of the scanned types:
    /// <list type="bullet">
    ///   <item><b>New form</b> (family, sub, direction): one table per direction, (family, sub) to a factory; a
    ///   <see cref="Direction.Both"/> model goes into both. Type to its place, for sending.</item>
    ///   <item><b>Legacy form</b> (an opcode enum value): opcode to a factory for every readable model and whether its
    ///   body carries a u32 size (as ZoneMessageManager kept it), and every model's type to its opcode.</item>
    /// </list>
    /// A place or a legacy client opcode used twice, a new-form family the family table does not have, or a sub given
    /// to a family without one (or missing for a family with one) throws when the registry is built.
    /// </summary>
    public sealed class ZoneMessageRegistry
    {
        /// <summary>A legacy readable model: its factory and whether the body has its u32 size in front.</summary>
        public readonly record struct LegacyEntry(Func<IReadable> Factory, bool PrependSize);

        private readonly Dictionary<ZoneMessageKey, Func<IReadable>> factories = new();
        private readonly Dictionary<ZoneMessageKey, Type> owners = new();
        private readonly Dictionary<Type, ZoneMessageKey> keys = new();
        private readonly HashSet<(ZoneBase, Direction)> families = new();
        private readonly Dictionary<ZoneMessageOpcode, LegacyEntry> legacyFactories = new();
        private readonly Dictionary<Type, ZoneMessageOpcode> legacyOpcodes = new();

        /// <summary>The family table the registry was built against.</summary>
        public IReadOnlyDictionary<ZoneBase, ZoneFamily> Families { get; }

        /// <summary>Legacy form: opcode to the factory of its readable model.</summary>
        public IReadOnlyDictionary<ZoneMessageOpcode, LegacyEntry> LegacyFactories => legacyFactories;

        /// <summary>Legacy form: every model type to its opcode.</summary>
        public IReadOnlyDictionary<Type, ZoneMessageOpcode> LegacyOpcodes => legacyOpcodes;

        /// <summary>New form: every model type to its place (a Both model: its ToServer place).</summary>
        public IReadOnlyDictionary<Type, ZoneMessageKey> Keys => keys;

        /// <summary>New form: every registered place (Both models twice, once per direction).</summary>
        public IReadOnlyCollection<ZoneMessageKey> Places => factories.Keys;

        private ZoneMessageRegistry(IReadOnlyDictionary<ZoneBase, ZoneFamily> familyTable) => Families = familyTable;

        /// <summary>The registry of the protocol project's models against the 0.695 family table.</summary>
        public static ZoneMessageRegistry ForProtocol() => Build(ProtocolAssembly.Assembly.GetTypes(), ZoneFamilies.All);

        private static readonly Lazy<ZoneMessageRegistry> protocol = new(ForProtocol, System.Threading.LazyThreadSafetyMode.ExecutionAndPublication);

        /// <summary>The one registry of the protocol project's models (built on first use): what the world server, the
        /// services and <see cref="ZonePacket.Of"/> / <see cref="ZoneWire"/> use.</summary>
        public static ZoneMessageRegistry Default => protocol.Value;

        /// <summary>The registry of <paramref name="types"/> (the ones without a [ZoneMessage] are skipped).</summary>
        public static ZoneMessageRegistry Build(IEnumerable<Type> types, IReadOnlyDictionary<ZoneBase, ZoneFamily> familyTable)
        {
            var registry = new ZoneMessageRegistry(familyTable);
            foreach (Type type in types)
            {
                ZoneMessageAttribute attribute = type.GetCustomAttribute<ZoneMessageAttribute>();
                if (attribute == null)
                    continue;
                if (attribute.IsLegacy())
                    registry.AddLegacy(type, attribute);
                else
                    registry.Add(type, attribute);
            }
            return registry;
        }

        private void AddLegacy(Type type, ZoneMessageAttribute attribute)
        {
            if (typeof(IReadable).IsAssignableFrom(type)
                && !legacyFactories.TryAdd(attribute.Opcode, new LegacyEntry(MessageHandlers.Factory<Func<IReadable>>(type), attribute.PrependSize)))
                throw new InvalidOperationException($"zone opcode {attribute.Opcode} has two readable models: "
                    + $"{FactoryOwner(attribute.Opcode)} and {type.FullName}");
            legacyOpcodes.Add(type, attribute.Opcode);
        }

        private string FactoryOwner(ZoneMessageOpcode opcode)
            => legacyOpcodes.Where(p => p.Value == opcode && typeof(IReadable).IsAssignableFrom(p.Key)).Select(p => p.Key.FullName).FirstOrDefault();

        private void Add(Type type, ZoneMessageAttribute attribute)
        {
            if (!Families.TryGetValue(attribute.Family, out ZoneFamily family))
                throw new InvalidOperationException($"{type.FullName}: family 0x{(ushort)attribute.Family:X} is not in the family table");
            if ((family.Width == SubWidth.None) != (attribute.Sub == null))
                throw new InvalidOperationException($"{type.FullName}: family {attribute.Family} "
                    + (family.Width == SubWidth.None ? "has no sub-opcode, the model gives one" : $"has a {family.Width} sub-opcode, the model gives none"));
            if (attribute.Sub is uint sub && family.Width != SubWidth.U32 && sub >> (8 * family.SubBytes) != 0)
                throw new InvalidOperationException($"{type.FullName}: sub 0x{sub:X} does not fit the family's {family.Width}");
            Func<IReadable> factory = typeof(IReadable).IsAssignableFrom(type) && type.GetConstructor(Type.EmptyTypes) != null
                ? MessageHandlers.Factory<Func<IReadable>>(type) : null;
            Direction[] directions = attribute.Direction == Direction.Both
                ? new[] { Direction.ToServer, Direction.ToClient } : new[] { attribute.Direction };
            foreach (Direction direction in directions)
            {
                var key = new ZoneMessageKey(attribute.Family, attribute.Sub, direction);
                if (owners.TryGetValue(key, out Type other))
                    throw new InvalidOperationException($"{key} has two models: {other.FullName} and {type.FullName}");
                owners.Add(key, type);
                factories.Add(key, factory);
                families.Add((attribute.Family, direction));
            }
            keys.Add(type, new ZoneMessageKey(attribute.Family, attribute.Sub, directions[0]));
        }

        /// <summary>New form: the model class at a place, if any.</summary>
        public bool TryGetModel(ZoneMessageKey key, out Type type) => owners.TryGetValue(key, out type);

        /// <summary>A family has at least one new-form model in this direction.</summary>
        public bool HasModels(ZoneBase family, Direction direction) => families.Contains((family, direction));

        /// <summary>A new instance of the new-form model at (family, sub, direction); false when there is none.</summary>
        public bool TryCreate(ZoneBase family, uint? sub, Direction direction, out IReadable message)
        {
            message = factories.TryGetValue(new ZoneMessageKey(family, sub, direction), out Func<IReadable> factory) ? factory?.Invoke() : null;
            return message != null;
        }

        /// <summary>
        /// The (family, sub) a legacy opcode value stands for, read the way the legacy codec writes it: the u16 base from the
        /// first two wire bytes, then the remaining enum bytes as the start of the sub (little endian). Null for a value
        /// whose base is not in the family table. <paramref name="subBytes"/>: how many sub bytes the value holds (0 for a
        /// bare base, whose legacy model reads the sub from the body itself).
        /// </summary>
        public (ZoneBase Family, uint Sub, int SubBytes)? LegacyPlace(ZoneMessageOpcode opcode)
        {
            byte[] wire = ZoneOpcodeCodec.GetOpcodeBytes(opcode);
            var family = (ZoneBase)(wire[0] | wire[1] << 8);
            if (!Families.ContainsKey(family))
                return null;
            uint sub = 0;
            int subBytes = 0;
            for (int i = 2; i < wire.Length; i++, subBytes++)
                sub |= (uint)wire[i] << (8 * (i - 2));
            return (family, sub, subBytes);
        }
    }
}

// IDefinitionUpgrader.cs: schema upgrades of definition documents and of the server owner's patches (rewrite step S7;
// docs/refactor-plan.md, "Static data").

namespace LandmarkEmulator.Definitions
{
    /// <summary>
    /// Turns a document of one kind from schema version <see cref="FromSchema"/> into <see cref="FromSchema"/> + 1 (a
    /// field renamed or moved, a value re-coded). A kind whose <c>[DefinitionKind(Schema = n)]</c> goes up ships one
    /// upgrader per step. The definition seeder runs them on the world database's stored baselines <b>and</b> on the
    /// owner's merge patches (a patch is a partial document: a rename moves the patch's field too, so the edit survives
    /// the upgrade), before it merges the new baseline. An upgrader changes the object in place; it must accept a partial
    /// document (any field may be missing) and must not throw for one.
    /// </summary>
    public interface IDefinitionUpgrader
    {
        /// <summary>The kind id.</summary>
        string Kind { get; }

        /// <summary>The schema version this upgrader reads; it writes the next one.</summary>
        int FromSchema { get; }

        /// <summary>Rewrites <paramref name="document"/> (a whole document or a merge patch) in place.</summary>
        void Upgrade(JsonObject document);
    }

    /// <summary>
    /// The upgraders the seeder uses: <see cref="Default"/> finds every <see cref="IDefinitionUpgrader"/> of this
    /// project by reflection (no central list), <see cref="Of"/> takes a given set (tests).
    /// </summary>
    public sealed class DefinitionUpgraders
    {
        private readonly Dictionary<(string Kind, int From), IDefinitionUpgrader> steps = new();

        private static readonly Lazy<DefinitionUpgraders> defaultUpgraders = new(() => Of(typeof(DefinitionUpgraders).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(IDefinitionUpgrader).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null)
            .OrderBy(t => t.FullName, StringComparer.Ordinal)
            .Select(t => (IDefinitionUpgrader)Activator.CreateInstance(t))
            .ToArray()));

        /// <summary>Every upgrader of this project.</summary>
        public static DefinitionUpgraders Default => defaultUpgraders.Value;

        /// <summary>A registry of these upgraders; two for the same kind and step are refused.</summary>
        public static DefinitionUpgraders Of(params IDefinitionUpgrader[] upgraders)
        {
            var registry = new DefinitionUpgraders();
            foreach (IDefinitionUpgrader upgrader in upgraders)
                if (!registry.steps.TryAdd((upgrader.Kind, upgrader.FromSchema), upgrader))
                    throw new DefinitionException($"Two upgraders of kind '{upgrader.Kind}' from schema {upgrader.FromSchema}.");
            return registry;
        }

        /// <summary>The number of upgraders.</summary>
        public int Count => steps.Count;

        /// <summary>
        /// A copy of <paramref name="document"/> upgraded from schema <paramref name="from"/> to <paramref name="to"/>;
        /// the same document when the versions are equal. Throws when a step is missing or the document is newer than
        /// the code (<paramref name="from"/> &gt; <paramref name="to"/>).
        /// </summary>
        public JsonObject Upgrade(string kind, int from, int to, JsonObject document)
        {
            if (from > to)
                throw new DefinitionException($"Kind '{kind}': a stored document has schema {from}, newer than this code's {to}; it needs newer code.");
            if (from == to || document == null)
                return document;
            var copy = (JsonObject)document.DeepClone();
            for (int version = from; version < to; version++)
            {
                if (!steps.TryGetValue((kind, version), out IDefinitionUpgrader upgrader))
                    throw new DefinitionException($"Kind '{kind}': no upgrader from schema {version} to {version + 1}.");
                upgrader.Upgrade(copy);
            }
            return copy;
        }
    }
}

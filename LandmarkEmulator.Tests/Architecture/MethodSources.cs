// MethodSources.cs: the source file of a compiled method, from the assembly's portable PDB (rewrite step H7a): lets the
// reflection-based architecture tests say which file, and so which lane, a method lives in.
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;

namespace LandmarkEmulator.Tests.Architecture
{
    /// <summary>
    /// The repository-relative source file of a method (<c>/</c> separators), read from the portable PDB next to its
    /// assembly (the test build's Debug output has one). A method without a body or sequence points (an interface or
    /// abstract member) takes the file of its type: the file named after its outermost type in the folder of another
    /// method of that type, else in the folder its namespace names.
    /// </summary>
    internal static class MethodSources
    {
        private static readonly Dictionary<Assembly, MetadataReader> readers = new();
        private static readonly List<MetadataReaderProvider> providers = new();
        private static readonly object gate = new();

        private static MetadataReader ReaderOf(Assembly assembly)
        {
            lock (gate)
            {
                if (readers.TryGetValue(assembly, out MetadataReader known))
                    return known;
                string pdb = Path.ChangeExtension(assembly.Location, ".pdb");
                if (!File.Exists(pdb))
                    throw new FileNotFoundException($"{pdb} is missing: the architecture tests read method locations from the "
                        + "test build's portable PDBs");
                MetadataReaderProvider provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
                providers.Add(provider);
                return readers[assembly] = provider.GetMetadataReader();
            }
        }

        /// <summary>The method's own file from its sequence points, or null when it has none.</summary>
        private static string OwnFile(MethodBase method)
        {
            MetadataReader pdb = ReaderOf(method.Module.Assembly);
            MethodDefinitionHandle handle = MetadataTokens.MethodDefinitionHandle(method.MetadataToken);
            MethodDebugInformation info = pdb.GetMethodDebugInformation(handle);
            DocumentHandle document = info.Document;
            if (document.IsNil)
                foreach (SequencePoint point in info.GetSequencePoints())
                {
                    document = point.Document;
                    break;
                }
            return document.IsNil ? null : Relative(pdb.GetString(pdb.GetDocument(document).Name));
        }

        /// <summary>A PDB document path as a repository path: from the first project folder (<c>LandmarkEmulator.*</c>) on,
        /// so a build's own checkout path or a deterministic build's <c>/_/</c> prefix makes no difference.</summary>
        private static string Relative(string documentPath)
        {
            string path = documentPath.Replace('\\', '/');
            int at = path.IndexOf("/LandmarkEmulator.", StringComparison.Ordinal);
            return at < 0 ? path : path[(at + 1)..];
        }

        /// <summary>The source file of <paramref name="method"/> (see the class summary); null when none is found.</summary>
        public static string FileOf(MethodBase method)
        {
            if (OwnFile(method) is string own)
                return own;
            Type outer = method.DeclaringType;
            while (outer.DeclaringType != null)
                outer = outer.DeclaringType;
            string name = outer.Name.Split('`')[0] + ".cs";
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance
                | BindingFlags.DeclaredOnly;
            foreach (MethodBase other in outer.GetMethods(all).Cast<MethodBase>().Concat(outer.GetConstructors(all)))
                if (OwnFile(other) is string sibling)
                    return sibling[..(sibling.LastIndexOf('/') + 1)] + name;
            string project = outer.Assembly.GetName().Name;
            string ns = outer.Namespace ?? "";
            string folder = ns.StartsWith(project + ".", StringComparison.Ordinal) ? ns[(project.Length + 1)..].Replace('.', '/') : "";
            string dir = $"{project}/{(folder.Length > 0 ? folder + "/" : "")}";
            if (File.Exists(Repo.PathOf((dir + name).Split('/'))))
                return dir + name;
            // A type declared in another type's file (an interface beside the class that uses it): the folder's file that
            // declares it.
            var declaration = new Regex($@"\b(class|interface|struct|record|enum)\s+{Regex.Escape(outer.Name.Split('`')[0])}\b");
            return Repo.SourcesUnder(project, folder).FirstOrDefault(f => f.LastIndexOf('/') == dir.Length - 1
                && declaration.IsMatch(File.ReadAllText(Repo.PathOf(f.Split('/')))));
        }
    }
}

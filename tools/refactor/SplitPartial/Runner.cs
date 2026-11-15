// Runner.cs: the disk side of SplitPartial. Reads the map and the source file, finds the other partial parts of the
// class in the same project, runs the in-memory Splitter, prints the plan, and writes the files only when the whole
// split is accepted (all-or-nothing).

namespace SplitPartial;

internal static class Runner
{
    /// <summary>
    /// Runs one map. Exit codes: 0 = done (or planned, with <paramref name="dryRun"/>), 1 = refused (nothing written),
    /// 2 = the map or the source file could not be read.
    /// </summary>
    public static int Run(string mapPath, bool dryRun, TextWriter output, TextWriter error)
    {
        SplitMap map;
        try
        {
            map = SplitMap.Parse(File.ReadAllText(mapPath));
        }
        catch (Exception e) when (e is MapException or IOException or UnauthorizedAccessException)
        {
            error.WriteLine($"error: {mapPath}: {e.Message}");
            return 2;
        }

        string? source = ResolveSource(map.File, mapPath);
        if (source == null)
        {
            error.WriteLine($"error: source file \"{map.File}\" not found (relative to the current directory or any folder above the map)");
            return 2;
        }

        string text;
        bool bom;
        try
        {
            (text, bom) = FileCodec.Read(source);
        }
        catch (Exception e) when (e is IOException or System.Text.DecoderFallbackException)
        {
            error.WriteLine($"error: cannot read {source} as UTF-8: {e.Message}");
            return 2;
        }

        string simpleName = map.Class.Split('.')[^1];
        List<OtherFile> others = FindOtherParts(source, simpleName);
        SplitResult result = Splitter.Split(source, text, map, others, File.Exists);

        output.WriteLine($"SplitPartial: {source}{(bom ? " (BOM)" : "")}");
        foreach (string line in result.Plan)
            output.WriteLine(line);
        foreach (string w in result.Warnings)
            output.WriteLine("warning: " + w);
        if (!result.Ok)
        {
            foreach (string e in result.Errors)
                error.WriteLine("error: " + e);
            error.WriteLine("nothing written.");
            return 1;
        }
        if (dryRun)
        {
            output.WriteLine("dry run: nothing written.");
            return 0;
        }

        // Part files first: if anything fails half-way, the main file still holds every member.
        foreach (OutputFile part in result.Parts)
        {
            FileCodec.Write(part.Path, part.Text, bom);
            output.WriteLine($"wrote {part.Path}");
        }
        FileCodec.Write(source, result.MainText!, bom);
        output.WriteLine($"wrote {source}");
        return 0;
    }

    /// <summary>
    /// The map's "file" is repo-relative. It is looked up relative to the current directory first, then relative to
    /// the map's folder and each folder above it (so a map kept anywhere inside the repository works from anywhere).
    /// </summary>
    internal static string? ResolveSource(string file, string mapPath)
    {
        if (Path.IsPathRooted(file))
            return File.Exists(file) ? Path.GetFullPath(file) : null;
        string fromCwd = Path.GetFullPath(file);
        if (File.Exists(fromCwd))
            return fromCwd;
        for (DirectoryInfo? d = new FileInfo(Path.GetFullPath(mapPath)).Directory; d != null; d = d.Parent)
        {
            string candidate = Path.Combine(d.FullName, file);
            if (File.Exists(candidate))
                return Path.GetFullPath(candidate);
        }
        return null;
    }

    /// <summary>
    /// The .cs files of the source's project (the nearest folder above it holding a .csproj; the source folder when
    /// there is none) that may declare another part of the class: they mention "partial" and the class name.
    /// bin/ and obj/ are skipped.
    /// </summary>
    internal static List<OtherFile> FindOtherParts(string source, string className)
    {
        string root = Path.GetDirectoryName(source)!;
        for (DirectoryInfo? d = new DirectoryInfo(root); d != null; d = d.Parent)
        {
            if (d.EnumerateFiles("*.csproj").Any())
            {
                root = d.FullName;
                break;
            }
        }

        var result = new List<OtherFile>();
        foreach (string path in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(root, path).Replace('\\', '/');
            if (rel.StartsWith("bin/", StringComparison.OrdinalIgnoreCase) || rel.StartsWith("obj/", StringComparison.OrdinalIgnoreCase)
                || rel.Contains("/bin/", StringComparison.OrdinalIgnoreCase) || rel.Contains("/obj/", StringComparison.OrdinalIgnoreCase))
                continue;
            if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(source), StringComparison.OrdinalIgnoreCase))
                continue;
            string body;
            try
            {
                body = FileCodec.Read(path).Text;
            }
            catch (Exception e) when (e is IOException or System.Text.DecoderFallbackException)
            {
                continue;
            }
            if (body.Contains("partial", StringComparison.Ordinal) && body.Contains(className, StringComparison.Ordinal))
                result.Add(new OtherFile(path, body));
        }
        return result;
    }
}

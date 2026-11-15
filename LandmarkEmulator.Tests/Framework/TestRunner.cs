namespace LandmarkEmulator.Tests.Framework
{
    /// <summary>
    /// The console runner for the xUnit-style tests in this assembly: every public class with [Fact] / [Theory] methods, a
    /// new instance per test (and per data row), Dispose after. Arguments are name filters (substring of
    /// "Class.Method"); none = everything. Exit code 0 when nothing failed.
    ///
    /// <para>Environment (both optional; tools/refactor/buildq.sh passes them through):</para>
    /// <list type="bullet">
    ///   <item><c>TEST_ORDER=reverse</c>: runs everything in the reverse of the normal order (classes, then the tests of
    ///     each class, then the data rows of each theory). The normal order is fixed (classes by full name, tests by
    ///     declaration), so a test that only passes after another one, or a golden that depends on what ran before it,
    ///     shows up when the order is turned round (docs/refactor-plan.md, step 1a-det: goldens are recorded forward and
    ///     reverse and must match). <c>forward</c> or unset = the normal order; anything else is refused.</item>
    ///   <item><c>TEST_FILTER=a;b</c>: name filters as the arguments take them, separated by <c>;</c> or <c>,</c>; added
    ///     to the arguments (handy where the runner's command line is fixed, e.g. buildq.sh test).</item>
    ///   <item><c>TEST_EACH=1</c>: every class with a selected test runs alone, in a process of its own
    ///     (<see cref="RunEachAlone"/>): <c>TEST_EACH=1 TEST_FILTER=Golden tools/refactor/buildq.sh test</c> shows a golden
    ///     that only passes after another test (the filtered recording of docs/packets/recipe.md runs a class alone).</item>
    /// </list>
    /// Examples: <c>TEST_ORDER=reverse tools/refactor/buildq.sh test</c>;
    /// <c>GOLDEN_RECORD=1 TEST_FILTER=Golden dotnet LandmarkEmulator.Tests.dll</c> then
    /// <c>TEST_ORDER=reverse TEST_FILTER=Golden dotnet LandmarkEmulator.Tests.dll</c> (record, then check the other way).
    /// </summary>
    public static class TestRunner
    {
        public static int Main(string[] args)
        {
            // The tests compare invariant text and floats; the runner never depends on the machine's culture.
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            bool verbose = args.Contains("-v");
            // The server logs through NLog (its nlog.config is copied beside the tests): silent unless asked for ("-log").
            if (!args.Contains("-log"))
                NLog.LogManager.Configuration = new NLog.Config.LoggingConfiguration();
            string[] filters = args.Where(a => a != "-v" && a != "-log")
                .Concat((Environment.GetEnvironmentVariable("TEST_FILTER") ?? "").Split(new[] { ';', ',' },
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .ToArray();
            string order = Environment.GetEnvironmentVariable("TEST_ORDER")?.Trim().ToLowerInvariant();
            bool reverse = order == "reverse";
            if (!string.IsNullOrEmpty(order) && order != "forward" && !reverse)
            {
                Console.WriteLine($"TEST_ORDER={order}: unknown (forward or reverse).");
                return 2;
            }
            if (reverse)
                Console.WriteLine("Test order: reverse (TEST_ORDER).");

            int passed = 0, failed = 0, skipped = 0;
            var failures = new List<string>();
            var skips = new List<string>();
            var clock = Stopwatch.StartNew();

            IEnumerable<Type> classes = typeof(TestRunner).Assembly.GetTypes()
                .Where(t => t.IsClass && t.IsPublic && !t.IsAbstract || t.IsClass && t.IsPublic && t.IsSealed && t.IsAbstract)
                .OrderBy(t => t.FullName, StringComparer.Ordinal);
            if (reverse)
                classes = classes.Reverse();
            string onlyClass = Environment.GetEnvironmentVariable(ClassVariable);
            if (!string.IsNullOrEmpty(onlyClass))
                classes = classes.Where(t => t.FullName == onlyClass);
            if (Environment.GetEnvironmentVariable(EachVariable) == "1")
                return RunEachAlone(classes.Where(t => Tests(t).Any(m => Matches(t, m, filters))).ToList(), args);
            foreach (Type type in classes)
            {
                IEnumerable<MethodInfo> methods = Tests(type);
                if (reverse)
                    methods = methods.Reverse();
                foreach (MethodInfo method in methods)
                {
                    string name = $"{type.Name}.{method.Name}";
                    if (!Matches(type, method, filters))
                        continue;
                    FactAttribute fact = method.GetCustomAttribute<FactAttribute>();
                    if (!string.IsNullOrEmpty(fact.Skip))
                    {
                        skipped++;
                        skips.Add($"{name}: {fact.Skip}");
                        continue;
                    }

                    List<object[]> rows;
                    if (fact is TheoryAttribute)
                    {
                        rows = new List<object[]>();
                        try
                        {
                            foreach (InlineDataAttribute inline in method.GetCustomAttributes<InlineDataAttribute>())
                                rows.Add(inline.Data);
                            foreach (MemberDataAttribute member in method.GetCustomAttributes<MemberDataAttribute>())
                                rows.AddRange(member.GetData(method));
                        }
                        catch (Exception e)
                        {
                            failed++;
                            failures.Add($"{name} (data): {Describe(e)}");
                            continue;
                        }
                        if (rows.Count == 0)
                        {
                            failed++;
                            failures.Add($"{name}: no data rows.");
                            continue;
                        }
                    }
                    else
                        rows = new List<object[]> { Array.Empty<object>() };
                    if (reverse)
                        rows.Reverse();

                    foreach (object[] row in rows)
                    {
                        string label = rows.Count == 1 && row.Length == 0 ? name : $"{name}({string.Join(", ", row.Select(Format))})";
                        try
                        {
                            object instance = method.IsStatic ? null : Activator.CreateInstance(type);
                            try
                            {
                                object result = method.Invoke(instance, Convert(row, method.GetParameters()));
                                if (result is System.Threading.Tasks.Task task)
                                    task.GetAwaiter().GetResult();
                            }
                            finally
                            {
                                (instance as IDisposable)?.Dispose();
                            }
                            passed++;
                            if (verbose)
                                Console.WriteLine($"  ok    {label}");
                        }
                        catch (Exception e) when (Unwrap(e) is SkipException skip)
                        {
                            skipped++;
                            skips.Add($"{label}: {skip.Message}");
                        }
                        catch (Exception e)
                        {
                            failed++;
                            failures.Add($"{label}: {Describe(e)}");
                            if (verbose)
                                Console.WriteLine($"  FAIL  {label}");
                        }
                    }
                }
            }

            foreach (string failure in failures)
                Console.WriteLine($"[FAIL] {failure}\n");
            foreach (string skip in skips)
                Console.WriteLine($"[SKIP] {skip}");
            Console.WriteLine($"Tests: {passed + failed + skipped} total, {passed} passed, {failed} failed, {skipped} skipped "
                + $"({clock.Elapsed.TotalSeconds:0.0} s).");
            return failed == 0 ? 0 : 1;
        }

        /// <summary>The environment variable that runs every selected class alone (<see cref="RunEachAlone"/>).</summary>
        private const string EachVariable = "TEST_EACH";

        /// <summary>The environment variable that limits a run to one class, by its full name (set for each child run).</summary>
        private const string ClassVariable = "TEST_CLASS";

        /// <summary>A class's tests ([Fact] and [Theory] methods) in declaration order.</summary>
        private static IEnumerable<MethodInfo> Tests(Type type)
            => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                .Where(m => m.GetCustomAttribute<FactAttribute>() != null).OrderBy(m => m.MetadataToken);

        /// <summary>Does the test pass the name filters (substring of "Class.Method" or of the class's full name)?</summary>
        private static bool Matches(Type type, MethodInfo method, string[] filters)
            => filters.Length == 0 || filters.Any(f => $"{type.Name}.{method.Name}".Contains(f, StringComparison.OrdinalIgnoreCase)
                || (type.FullName ?? "").Contains(f, StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// <c>TEST_EACH=1</c>: runs every class that has a selected test in a process of its own (this assembly again, with
        /// <c>TEST_CLASS</c> set to the class and the same filters, order and environment), so each class starts from a
        /// fresh process, as a filtered run of that class alone would (Phase 6: a golden that only passes after another
        /// test set some static state fails here). Prints a line per class and every failure of a child, then the usual
        /// summary line over all children; exit 1 when a child failed or gave no summary.
        /// </summary>
        private static int RunEachAlone(List<Type> classes, string[] args)
        {
            var clock = Stopwatch.StartNew();
            var summary = new Regex(@"^Tests: (\d+) total, (\d+) passed, (\d+) failed, (\d+) skipped", RegexOptions.Multiline);
            int total = 0, passed = 0, failed = 0, skipped = 0, broken = 0;
            Console.WriteLine($"Each class alone ({EachVariable}): {classes.Count} classes.");
            foreach (Type type in classes)
            {
                var start = new ProcessStartInfo(Environment.ProcessPath!)
                {
                    WorkingDirectory = AppContext.BaseDirectory,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                };
                start.ArgumentList.Add(typeof(TestRunner).Assembly.Location);
                foreach (string arg in args)
                    start.ArgumentList.Add(arg);
                start.Environment.Remove(EachVariable);
                start.Environment[ClassVariable] = type.FullName;
                using Process child = Process.Start(start)!;
                Task<string> errors = child.StandardError.ReadToEndAsync();
                string output = child.StandardOutput.ReadToEnd();
                child.WaitForExit();
                string stderr = errors.Result;
                Match m = summary.Match(output);
                if (!m.Success)
                {
                    broken++;
                    Console.WriteLine($"[FAIL] {type.FullName} alone: no summary line (exit {child.ExitCode})\n{output}{stderr}\n");
                    continue;
                }
                int[] n = Enumerable.Range(1, 4).Select(i => int.Parse(m.Groups[i].Value)).ToArray();
                total += n[0];
                passed += n[1];
                failed += n[2];
                skipped += n[3];
                Console.WriteLine($"  alone {type.FullName}: {n[1]} passed, {n[2]} failed, {n[3]} skipped");
                if (n[2] > 0 || n[3] > 0)
                    foreach (string line in output.Split('\n').Where(l => l.StartsWith("[FAIL]") || l.StartsWith("[SKIP]") || l.StartsWith("    ")))
                        Console.WriteLine(line.TrimEnd('\r'));
            }
            Console.WriteLine($"Tests: {total} total, {passed} passed, {failed + broken} failed, {skipped} skipped "
                + $"({clock.Elapsed.TotalSeconds:0.0} s, {classes.Count} classes each alone).");
            return failed + broken == 0 ? 0 : 1;
        }

        private static object[] Convert(object[] row, ParameterInfo[] parameters)
        {
            if (row.Length != parameters.Length)
                throw new XunitException($"Data row has {row.Length} value(s), the test takes {parameters.Length}.");
            var args = new object[row.Length];
            for (int i = 0; i < row.Length; i++)
            {
                Type target = parameters[i].ParameterType;
                object value = row[i];
                if (value != null && !target.IsInstanceOfType(value) && value is IConvertible)
                    value = target.IsEnum ? Enum.ToObject(target, value) : System.Convert.ChangeType(value, target,
                        System.Globalization.CultureInfo.InvariantCulture);
                args[i] = value;
            }
            return args;
        }

        private static Exception Unwrap(Exception e)
        {
            while (e is TargetInvocationException { InnerException: not null } t)
                e = t.InnerException;
            return e;
        }

        private static string Describe(Exception e)
        {
            e = Unwrap(e);
            if (e is XunitException)
                return e.Message + "\n    " + FirstFrames(e);
            return $"{e.GetType().Name}: {e.Message}\n    {FirstFrames(e)}";
        }

        private static string FirstFrames(Exception e)
            => string.Join("\n    ", (e.StackTrace ?? "").Split('\n').Select(l => l.Trim())
                .Where(l => l.Length > 0 && !l.Contains("Xunit.Assert") && !l.Contains("System.Reflection") && !l.Contains("System.RuntimeMethodHandle"))
                .Take(6));

        private static string Format(object value) => value switch
        {
            null => "null",
            string s => $"\"{s}\"",
            Type t => t.Name,
            float f => f.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            double d => d.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
            _ => value.ToString()
        };
    }
}

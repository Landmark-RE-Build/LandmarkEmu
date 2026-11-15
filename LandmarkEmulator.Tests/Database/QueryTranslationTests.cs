// These usings matter: System (MemoryExtensions) and System.Linq (Enumerable) are what make C# 14 choose between
// MemoryExtensions.Contains(ReadOnlySpan<T>, T) and Enumerable.Contains(IEnumerable<T>, T) for `array.Contains(x)`.
// They are global usings of the server projects too, so the expressions below bind exactly like the server code they
// mirror. (Both are also global usings of this project; they are repeated here so the test does not depend on that.)
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

namespace LandmarkEmulator.Tests.Database
{
    /// <summary>
    /// EF Core query translation, checked WITHOUT a database: every server query that filters on a LOCAL collection
    /// (<c>ids.Contains(row.Id)</c>, <c>Enumerable.Contains(kinds, row.Kind)</c>, <c>list.Select(..).Contains(..)</c>) is
    /// translated to SQL by the real MySQL provider (Pomelo) with a fixed server version, through
    /// <see cref="EntityFrameworkQueryableExtensions.ToQueryString"/>, which builds the SQL but opens no connection.
    ///
    /// Why: a query that EF Core cannot translate only fails when it runs, against a database, and only on the code path
    /// that runs it (a dev reset, a site deletion...). Phase 0 of the rework found one: after the global-usings pass,
    /// C# 14 bound <c>kinds.Contains(u.Kind)</c> on the <c>uint[]</c> in <c>Unlocks.Clear</c> to
    /// <c>MemoryExtensions.Contains(ReadOnlySpan&lt;uint&gt;, uint)</c> through the new implicit array-to-span conversion.
    /// Inside an EF query that puts a span into the expression tree, which EF Core 9 cannot translate, and no test saw
    /// it. The fix spells out <c>Enumerable.Contains(kinds, u.Kind)</c>.
    ///
    /// How the queries are covered, and why this way: the server builds these queries inline inside methods that also
    /// run them (<c>RemoveRange(c.X.Where(...))</c>, <c>.ToList()</c>, <c>.Any(...)</c>) against the live database
    /// singleton. Pulling each query out into a static method the test could call would change the IL of the server
    /// methods (new methods, the lambdas move), which this structure-only phase must not do. So each test below builds
    /// THE SAME expression (copied character for character from the server source, with locals of the same types) on an
    /// offline <see cref="CharacterContext"/>, and <see cref="Mirrors_StillMatchTheServerSource"/> checks that the server
    /// source still contains exactly that text. Change a query in the server: that test fails and names the case;
    /// update the case's <see cref="Mirror.Source"/> text and its test body together.
    ///
    /// Independently of the mirrors, <see cref="NoExpressionTreeUsesSpanMethods"/> scans the IL of every server
    /// assembly for an expression tree that references a span method (what the C# 14 binding produces), so a new query
    /// with the same problem anywhere fails here even before it gets a mirror.
    ///
    /// Not covered here because they run on the client side: <c>Mail.SendInbox</c> / <c>Mail.HasAttachment</c> filter
    /// with <c>.Any(...)</c> after <c>.ToList()</c> / <c>.AsEnumerable()</c>, i.e. in memory. The <c>.Any(pred)</c>
    /// queries on a DbSet that compare columns with scalars (Vendors, Props, AreaDefinitions, Friends, ShowcaseFollow,
    /// Commerce) use no local collection. The social database's queries (LandmarkEmulator.Database.Social) take
    /// <c>IReadOnlyCollection&lt;T&gt;</c>, which always binds Enumerable.Contains; the IL guard covers them.
    ///
    /// The cases were found by searching the server for <c>Contains(</c> / <c>.Any(</c> inside queries on a DbSet
    /// (the WorldServer and the character database it uses); a new such query should get a mirror here.
    /// </summary>
    public class QueryTranslationTests
    {
        /// <summary>
        /// A CharacterContext that never connects: the MySQL provider with an explicit server version (the server's own
        /// configuration asks the database for its version, which needs a connection) and a connection string for a host
        /// that does not exist. ToQueryString builds the SQL without opening it. The model (OnModelCreating) is the
        /// server's own.
        /// </summary>
        private sealed class OfflineCharacterContext : CharacterContext
        {
            public OfflineCharacterContext() : base(null)
            {
            }

            protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
                => optionsBuilder.UseMySql("Server=offline.invalid;Database=lmemu_offline;User ID=none",
                    new MySqlServerVersion(new Version(8, 0, 36)));
        }

        /// <summary>The same for the world tables (WorldContext, the world server's Db.World).</summary>
        private sealed class OfflineWorldContext : WorldContext
        {
            public OfflineWorldContext() : base(null, default)
            {
            }

            protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
                => optionsBuilder.UseMySql("Server=offline.invalid;Database=lmemu_offline;User ID=none",
                    new MySqlServerVersion(new Version(8, 0, 36)));
        }

        /// <summary>One mirrored server query: where it lives and its exact text (whitespace runs count as one space).</summary>
        private sealed record Mirror(string Name, string File, string Source);

        private static readonly Mirror UnlocksClear = new("Unlocks.Clear", "LandmarkEmulator.WorldServer/Game/Items/Unlocks.cs",
            "c.CharacterUnlock.Where(u => u.CharacterId == characterId && Enumerable.Contains(kinds, u.Kind))");
        private static readonly Mirror TemplateInstancesDelete = new("TemplateInstances.Delete", "LandmarkEmulator.WorldServer/Game/Construction/TemplateInstances.cs",
            "c.SiteTemplateInstance.Where(r => ids.Contains(r.Id))");
        private static readonly Mirror StudioCopyProducts = new("Templates.IsPlayerStudioCopy (products)", "LandmarkEmulator.WorldServer/Game/Construction/Templates.cs",
            "var sources = context.PlayerStudioProduct.Where(p => products.Contains(p.Id)).Select(p => p.TemplateId).ToList();");
        private static readonly Mirror StudioCopyTemplates = new("Templates.IsPlayerStudioCopy (templates)", "LandmarkEmulator.WorldServer/Game/Construction/Templates.cs",
            "return context.Template.Any(t => sources.Contains(t.Id) && t.Name == design.Name && t.SizeX == design.SizeX && t.SizeY == design.SizeY && t.SizeZ == design.SizeZ && t.Materials == design.Materials);");
        private static readonly Mirror FreeDesignsProducts = new("Templates (free designs: products)", "LandmarkEmulator.WorldServer/Game/Construction/Templates.cs",
            "var sourceIds = context.PlayerStudioProduct.Where(p => products.Contains(p.Id)).Select(p => p.TemplateId).ToList();");
        private static readonly Mirror FreeDesignsTemplates = new("Templates (free designs: templates)", "LandmarkEmulator.WorldServer/Game/Construction/Templates.cs",
            "var sources = context.Template.Where(t => sourceIds.Contains(t.Id)) .Select(t => new TemplateModel { Name = t.Name, SizeX = t.SizeX, SizeY = t.SizeY, SizeZ = t.SizeZ, Materials = t.Materials })");
        private static readonly Mirror DeletedCharacterTemplates = new("Templates (designs of deleted characters)", "LandmarkEmulator.WorldServer/Game/Construction/Templates.cs",
            "List<TemplateModel> rows = context.Template.Where(t => ids.Contains(t.OwnerGuid)).ToList();");
        private static readonly Mirror ListedDesigns = new("Commerce.ListedDesigns", "LandmarkEmulator.WorldServer/Game/Economy/Commerce.Market.cs",
            "var designs = context.Template.Where(t => products.Select(p => p.TemplateId).Contains(t.Id)) .Select(t => new { t.Id, t.Materials })");
        private static readonly Mirror StaffQueueVerdicts = new("Commerce (staff queue verdicts)", "LandmarkEmulator.WorldServer/Game/Economy/Commerce.Review.cs",
            "var verdicts = context.PlayerStudioReview.Where(r => ids.Contains(r.ProductId) && r.Verdict != VerdictApprove) .Select(r => new { r.ProductId, r.Verdict })");
        private static readonly Mirror PropsStow = new("Props (stow)", "LandmarkEmulator.WorldServer/Game/Fixtures/Props.Removal.cs",
            "foreach (WorldPropModel stored in c.WorldProp.Where(p => ids.Contains(p.Id)))");
        private static readonly Mirror StoryToolsDelete = new("StoryTools.Delete", "LandmarkEmulator.WorldServer/Game/Games/StoryTools.Links.cs",
            "Save(c => c.WorldPropBinding.RemoveRange(c.WorldPropBinding.Where(b => ids.Contains(b.Id))));");
        private static readonly Mirror ClaimsOrphans = new("Claims (orphaned Special Access)", "LandmarkEmulator.WorldServer/Game/Sites/Claims.cs",
            "c.ClaimPermission.RemoveRange(c.ClaimPermission.Where(p => orphans.Contains(p.ClaimId))))");
        private static readonly Mirror ClaimsDelete = new("Claims (delete sites)", "LandmarkEmulator.WorldServer/Game/Sites/Claims.Lifecycle.cs",
            "c.ClaimPermission.RemoveRange(c.ClaimPermission.Where(p => ids.Contains(p.ClaimId)));");
        private static readonly Mirror LastOnline = new("CharacterDatabase.GetLastOnline", "LandmarkEmulator.Database.Character/CharacterDatabase.cs",
            "return context.Character.AsNoTracking().Where(c => ids.Contains(c.Id)) .ToDictionary(c => c.Id, c => c.LastOnline);");
        private static readonly Mirror CharacterNames = new("CharacterDatabase.GetCharacterNames", "LandmarkEmulator.Database.Character/CharacterDatabase.cs",
            "return context.Character.AsNoTracking().Where(c => set.Contains(c.Id)).ToDictionary(c => c.Id, c => c.Name);");

        private static readonly Mirror[] All =
        {
            UnlocksClear, TemplateInstancesDelete, StudioCopyProducts, StudioCopyTemplates, FreeDesignsProducts,
            FreeDesignsTemplates, DeletedCharacterTemplates, ListedDesigns, StaffQueueVerdicts, PropsStow,
            StoryToolsDelete, ClaimsOrphans, ClaimsDelete, LastOnline, CharacterNames,
        };

        /// <summary>
        /// Translates <paramref name="query"/> to SQL and checks that the local collection became part of it. A query EF
        /// Core cannot translate throws InvalidOperationException ("could not be translated") here.
        /// </summary>
        private static void AssertTranslates(Mirror mirror, IQueryable query, string column)
        {
            string sql;
            try
            {
                sql = query.ToQueryString();
            }
            catch (InvalidOperationException e)
            {
                Assert.Fail($"{mirror.Name} ({mirror.File}): EF Core cannot translate the query to SQL: {e.Message}");
                return;
            }
            Assert.True(sql.Contains("WHERE", StringComparison.Ordinal) && sql.Contains("`" + column + "`", StringComparison.Ordinal),
                $"{mirror.Name}: the SQL should filter on `{column}`:\n{sql}");
        }

        // ---- the mirrored queries ---------------------------------------------------------------------------------------
        // Each local has the type the server code gives it; the lambda text is copied from the server (Mirror.Source).

        [Fact]
        public void UnlocksClear_Translates()
        {
            using var c = new OfflineCharacterContext();
            ulong characterId = 7;
            uint[] kinds = { 1, 2 };   // `params uint[] kinds` in Unlocks.Clear: an array, the case C# 14 binds to spans
            AssertTranslates(UnlocksClear, c.CharacterUnlock.Where(u => u.CharacterId == characterId && Enumerable.Contains(kinds, u.Kind)), "kind");
        }

        [Fact]
        public void TemplateInstancesDelete_Translates()
        {
            using var c = new OfflineWorldContext();
            List<ulong> ids = new() { 1, 2 };
            AssertTranslates(TemplateInstancesDelete, c.SiteTemplateInstance.Where(r => ids.Contains(r.Id)), "id");
        }

        [Fact]
        public void TemplatesIsPlayerStudioCopy_Translates()
        {
            using var context = new OfflineCharacterContext();
            List<ulong> products = new() { 1, 2 };
            List<ulong> sources = new() { 3, 4 };
            var design = new TemplateModel { Name = "n", SizeX = 1, SizeY = 2, SizeZ = 3, Materials = "m" };
            AssertTranslates(StudioCopyProducts, context.PlayerStudioProduct.Where(p => products.Contains(p.Id)).Select(p => p.TemplateId), "id");
            // The server runs this one with .Any(pred); the predicate is what needs translating, so it is checked as a Where.
            AssertTranslates(StudioCopyTemplates, context.Template.Where(t => sources.Contains(t.Id) && t.Name == design.Name && t.SizeX == design.SizeX
                && t.SizeY == design.SizeY && t.SizeZ == design.SizeZ && t.Materials == design.Materials), "id");
        }

        [Fact]
        public void TemplatesFreeDesigns_Translates()
        {
            using var context = new OfflineCharacterContext();
            List<ulong> products = new() { 1, 2 };
            List<ulong> sourceIds = new() { 3, 4 };
            AssertTranslates(FreeDesignsProducts, context.PlayerStudioProduct.Where(p => products.Contains(p.Id)).Select(p => p.TemplateId), "id");
            AssertTranslates(FreeDesignsTemplates, context.Template.Where(t => sourceIds.Contains(t.Id))
                .Select(t => new TemplateModel { Name = t.Name, SizeX = t.SizeX, SizeY = t.SizeY, SizeZ = t.SizeZ, Materials = t.Materials }), "id");
        }

        [Fact]
        public void TemplatesOfDeletedCharacters_Translates()
        {
            using var context = new OfflineCharacterContext();
            List<ulong> ids = new() { 1, 2 };
            AssertTranslates(DeletedCharacterTemplates, context.Template.Where(t => ids.Contains(t.OwnerGuid)), "ownerGuid");
        }

        [Fact]
        public void CommerceListedDesigns_Translates()
        {
            using var context = new OfflineCharacterContext();
            List<PlayerStudioProductModel> products = new() { new PlayerStudioProductModel { TemplateId = 5 } };
            AssertTranslates(ListedDesigns, context.Template.Where(t => products.Select(p => p.TemplateId).Contains(t.Id))
                .Select(t => new { t.Id, t.Materials }), "id");
        }

        /// <summary>
        /// Decision D1: the character context's query filter on player_studio_product. A world's context (GalleryWorldId
        /// set) filters by worldId in SQL, so a world reads only its own claim listings, every design and every listing
        /// made before the column (0); without a world (0: other processes, tests) the filter keeps every row. A listing a
        /// world adds is stamped with its id, a design and a listing that has a world are left as they are.
        /// </summary>
        [Fact]
        public void GalleryListings_AreFilteredAndStampedByWorld()
        {
            Assert.Equal(Commerce.ItemClaim, CharacterContext.GalleryListingItemType, "the gallery listing item type");
            Assert.Equal(0u, CharacterContext.GalleryWorld, "no world outside the world server's start-up");
            using var world2 = new OfflineCharacterContext { GalleryWorldId = 2 };
            string sql = world2.PlayerStudioProduct.Where(p => p.Status == 1 && p.ItemType == Commerce.ItemClaim).ToQueryString();
            Assert.Contains("`worldId`", sql);
            Assert.Contains("GalleryWorldId", sql);
            Assert.Contains("`itemType`", sql);

            var listing = new PlayerStudioProductModel { ItemType = Commerce.ItemClaim, TemplateId = 5 };
            var design = new PlayerStudioProductModel { ItemType = Commerce.ItemDesign, TemplateId = 9 };
            var placed = new PlayerStudioProductModel { ItemType = Commerce.ItemClaim, TemplateId = 6, WorldId = 7 };
            world2.PlayerStudioProduct.AddRange(listing, design, placed);
            world2.StampGalleryWorld();
            Assert.Equal("2,0,7", $"{listing.WorldId},{design.WorldId},{placed.WorldId}");

            using var noWorld = new OfflineCharacterContext();
            Assert.Equal(0u, noWorld.GalleryWorldId);
            var unstamped = new PlayerStudioProductModel { ItemType = Commerce.ItemClaim };
            noWorld.PlayerStudioProduct.Add(unstamped);
            noWorld.StampGalleryWorld();
            Assert.Equal(0u, unstamped.WorldId);
        }

        [Fact]
        public void CommerceStaffQueueVerdicts_Translates()
        {
            using var context = new OfflineCharacterContext();
            const uint VerdictApprove = 1;   // Commerce.VerdictApprove (private const uint)
            List<ulong> ids = new() { 1, 2 };
            AssertTranslates(StaffQueueVerdicts, context.PlayerStudioReview.Where(r => ids.Contains(r.ProductId) && r.Verdict != VerdictApprove)
                .Select(r => new { r.ProductId, r.Verdict }), "productId");
        }

        [Fact]
        public void PropsStow_Translates()
        {
            using var c = new OfflineWorldContext();
            HashSet<ulong> ids = new() { 1, 2 };   // inside.Select(p => p.Spawn.Guid).ToHashSet()
            AssertTranslates(PropsStow, c.WorldProp.Where(p => ids.Contains(p.Id)), "id");
        }

        [Fact]
        public void StoryToolsDelete_Translates()
        {
            using var c = new OfflineWorldContext();
            List<ulong> ids = new() { 1, 2 };
            AssertTranslates(StoryToolsDelete, c.WorldPropBinding.Where(b => ids.Contains(b.Id)), "id");
        }

        [Fact]
        public void ClaimsSpecialAccess_Translates()
        {
            using var c = new OfflineWorldContext();
            HashSet<ulong> orphans = new() { 1, 2 };
            List<ulong> ids = new() { 3, 4 };
            AssertTranslates(ClaimsOrphans, c.ClaimPermission.Where(p => orphans.Contains(p.ClaimId)), "claimId");
            AssertTranslates(ClaimsDelete, c.ClaimPermission.Where(p => ids.Contains(p.ClaimId)), "claimId");
        }

        [Fact]
        public void CharacterDatabaseLookups_Translate()
        {
            using var context = new OfflineCharacterContext();
            List<ulong> ids = new() { 1, 2 };
            List<ulong> set = new() { 3, 4 };
            AssertTranslates(LastOnline, context.Character.AsNoTracking().Where(c => ids.Contains(c.Id)), "id");
            AssertTranslates(CharacterNames, context.Character.AsNoTracking().Where(c => set.Contains(c.Id)), "id");
        }

        /// <summary>
        /// The failure this file exists for, kept as a check that the test setup can see it: the span-bound form of the
        /// Unlocks.Clear filter (what <c>kinds.Contains(u.Kind)</c> binds to under C# 14 with <c>System</c> imported)
        /// must NOT translate. If EF Core learns to translate it one day, this test says so, and the explicit
        /// <c>Enumerable.Contains</c> in the server becomes a style choice instead of a fix.
        /// </summary>
        [Fact]
        public void SpanBoundContains_DoesNotTranslate()
        {
            using var c = new OfflineCharacterContext();
            ulong characterId = 7;
            uint[] kinds = { 1, 2 };
            var query = c.CharacterUnlock.Where(u => u.CharacterId == characterId && kinds.Contains(u.Kind));
            string calls = string.Join(", ", MethodCalls(query.Expression));
            Assert.True(calls.Contains("MemoryExtensions.Contains", StringComparison.Ordinal),
                "the compiler is expected to bind kinds.Contains(..) on an array to MemoryExtensions.Contains here; calls: " + calls);
            Assert.Throws<InvalidOperationException>(() => query.ToQueryString());
        }

        /// <summary>"DeclaringType.Name" of every method call in an expression tree.</summary>
        private static List<string> MethodCalls(System.Linq.Expressions.Expression e)
        {
            var found = new List<string>();
            new CallCollector(found).Visit(e);
            return found;
        }

        private sealed class CallCollector(List<string> found) : System.Linq.Expressions.ExpressionVisitor
        {
            protected override System.Linq.Expressions.Expression VisitMethodCall(System.Linq.Expressions.MethodCallExpression node)
            {
                found.Add(node.Method.DeclaringType?.Name + "." + node.Method.Name);
                return base.VisitMethodCall(node);
            }
        }

        // ---- the mirrors still match the server ---------------------------------------------------------------------

        /// <summary>
        /// Every mirrored query text still appears in its server file (whitespace runs compared as one space). If this
        /// fails, the server query changed: update the case's source text AND the matching test above, so the test
        /// translates what the server really runs. Reverting Unlocks.Clear to <c>kinds.Contains(u.Kind)</c> fails here.
        /// </summary>
        [Fact]
        public void Mirrors_StillMatchTheServerSource()
        {
            var missing = new List<string>();
            foreach (Mirror m in All)
            {
                string source = Squash(Repo.Read(m.File.Split('/')));
                if (!source.Contains(Squash(m.Source), StringComparison.Ordinal))
                    missing.Add($"{m.Name}: {m.File} no longer contains: {m.Source}");
            }
            Assert.True(missing.Count == 0, "the server queries changed; update the mirrors:\n" + string.Join("\n", missing));
        }

        private static string Squash(string s) => Regex.Replace(s, @"\s+", " ");

        // ---- no expression tree in the server references a span method -----------------------------------------------

        /// <summary>
        /// The general guard: no method of a server assembly builds an expression tree that calls a span method.
        /// The C# compiler builds a lambda-to-expression-tree conversion with <c>ldtoken &lt;method&gt;</c> +
        /// <c>MethodBase.GetMethodFromHandle</c> for every method the lambda calls, and <c>ldtoken</c> of a METHOD is
        /// emitted for nothing else in C#. So an <c>ldtoken</c> of a method of <c>System.MemoryExtensions</c>,
        /// <c>System.ReadOnlySpan`1</c> or <c>System.Span`1</c> is exactly "a span inside an expression tree", which no
        /// EF Core query can translate (and which the C# 14 array-to-span binding produces silently, see the class
        /// summary). Scans every <c>LandmarkEmulator*.dll</c> next to the tests (the servers and their libraries).
        /// </summary>
        [Fact]
        public void NoExpressionTreeUsesSpanMethods()
        {
            var spanTypes = new HashSet<string>(StringComparer.Ordinal) { "System.MemoryExtensions", "System.ReadOnlySpan`1", "System.Span`1" };
            var hits = new List<string>();
            int assemblies = 0, methods = 0;
            foreach (string file in Directory.EnumerateFiles(AppContext.BaseDirectory, "LandmarkEmulator*.dll").OrderBy(f => f, StringComparer.Ordinal))
            {
                if (Path.GetFileName(file).StartsWith("LandmarkEmulator.Tests", StringComparison.Ordinal))
                    continue; // this file builds the span-bound form on purpose (SpanBoundContains_DoesNotTranslate)
                using var pe = new PEReader(File.OpenRead(file));
                if (!pe.HasMetadata)
                    continue;
                MetadataReader md = pe.GetMetadataReader();
                assemblies++;
                foreach (MethodDefinitionHandle mh in md.MethodDefinitions)
                {
                    MethodDefinition def = md.GetMethodDefinition(mh);
                    if (def.RelativeVirtualAddress == 0)
                        continue;
                    methods++;
                    foreach (int token in MethodTokensOfLdtoken(pe.GetMethodBody(def.RelativeVirtualAddress).GetILBytes()))
                    {
                        string declaring = DeclaringTypeName(md, MetadataTokens.EntityHandle(token));
                        if (declaring != null && spanTypes.Contains(declaring))
                            hits.Add($"{Path.GetFileName(file)}: {NestedName(md, def.GetDeclaringType())}::{md.GetString(def.Name)} "
                                + $"puts {declaring} into an expression tree");
                    }
                }
            }
            Assert.True(assemblies >= 5 && methods > 1000, $"the scan saw too little ({assemblies} assemblies, {methods} methods)");
            Assert.True(hits.Count == 0, "span methods inside expression trees (EF Core cannot translate them; write Enumerable.Contains(list, x) "
                + "instead of list.Contains(x) on an array):\n" + string.Join("\n", hits));
        }

        /// <summary>Operand size of every IL opcode (from System.Reflection.Emit.OpCodes), by opcode value.</summary>
        private static readonly Dictionary<ushort, OperandType> OpCodeOperands = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (OpCode)f.GetValue(null))
            .ToDictionary(o => (ushort)o.Value, o => o.OperandType);

        /// <summary>The tokens of every <c>ldtoken</c> in an IL body whose operand is a method (def, ref or spec).</summary>
        private static IEnumerable<int> MethodTokensOfLdtoken(byte[] il)
        {
            int i = 0;
            while (i < il.Length)
            {
                ushort value = il[i] == 0xFE && i + 1 < il.Length ? (ushort)(0xFE00 | il[i + 1]) : il[i];
                int start = i;
                i += value > 0xFF ? 2 : 1;
                if (!OpCodeOperands.TryGetValue(value, out OperandType operand))
                    yield break; // not valid IL from here on: stop rather than guess
                if (value == OpCodes.Ldtoken.Value)
                {
                    int token = BitConverter.ToInt32(il, i);
                    int table = token >> 24;
                    if (table == 0x06 || table == 0x0A || table == 0x2B) // MethodDef, MemberRef, MethodSpec
                        yield return token;
                }
                i += operand switch
                {
                    OperandType.InlineNone => 0,
                    OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                    OperandType.InlineVar => 2,
                    OperandType.InlineI8 or OperandType.InlineR => 8,
                    OperandType.InlineSwitch => 4 + 4 * BitConverter.ToInt32(il, i),
                    _ => 4,
                };
                if (i <= start)
                    yield break;
            }
        }

        /// <summary>Full name of the type that declares a method token ("System.MemoryExtensions"), or null.</summary>
        private static string DeclaringTypeName(MetadataReader md, EntityHandle handle)
        {
            switch (handle.Kind)
            {
                case HandleKind.MethodDefinition:
                    return TypeName(md, md.GetMethodDefinition((MethodDefinitionHandle)handle).GetDeclaringType());
                case HandleKind.MemberReference:
                    return TypeName(md, md.GetMemberReference((MemberReferenceHandle)handle).Parent);
                case HandleKind.MethodSpecification:
                    return DeclaringTypeName(md, md.GetMethodSpecification((MethodSpecificationHandle)handle).Method);
                default:
                    return null;
            }
        }

        /// <summary>"Ns.Outer/Inner" of a type definition (for messages: a lambda's closure class is nested in its type).</summary>
        private static string NestedName(MetadataReader md, TypeDefinitionHandle handle)
        {
            TypeDefinition t = md.GetTypeDefinition(handle);
            TypeDefinitionHandle outer = t.GetDeclaringType();
            return outer.IsNil ? md.GetString(t.Namespace) + "." + md.GetString(t.Name) : NestedName(md, outer) + "/" + md.GetString(t.Name);
        }

        /// <summary>"Namespace.Name" of a type def / ref, or of the generic type of a generic instantiation (type spec).</summary>
        private static string TypeName(MetadataReader md, EntityHandle handle)
        {
            switch (handle.Kind)
            {
                case HandleKind.TypeDefinition:
                {
                    TypeDefinition t = md.GetTypeDefinition((TypeDefinitionHandle)handle);
                    return md.GetString(t.Namespace) + "." + md.GetString(t.Name);
                }
                case HandleKind.TypeReference:
                {
                    TypeReference t = md.GetTypeReference((TypeReferenceHandle)handle);
                    return md.GetString(t.Namespace) + "." + md.GetString(t.Name);
                }
                case HandleKind.TypeSpecification:
                {
                    BlobReader blob = md.GetBlobReader(md.GetTypeSpecification((TypeSpecificationHandle)handle).Signature);
                    if (blob.ReadSignatureTypeCode() != SignatureTypeCode.GenericTypeInstance)
                        return null;
                    blob.ReadSignatureTypeCode(); // CLASS or VALUETYPE
                    return TypeName(md, blob.ReadTypeHandle());
                }
                default:
                    return null;
            }
        }
    }
}

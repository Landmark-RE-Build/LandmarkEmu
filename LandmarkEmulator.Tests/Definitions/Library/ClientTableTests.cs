namespace LandmarkEmulator.Tests.Definitions.Library
{
    /// <summary>
    /// The typed reader of the client's '^'-separated tables (ClientTable&lt;T&gt;, rewrite step S1): columns by header
    /// name, invariant numbers, strict and lenient cells, key lookups. Every table here is synthetic text written in the
    /// test (the header shapes of the client's tables, made-up values), never a copy of a client file.
    /// </summary>
    public sealed class ClientTableTests
    {
        public enum TestKind : byte
        {
            None = 0,
            Gun = 3,
        }

        [ClientTable("TestRecipes.txt", Key = nameof(Id))]
        public sealed class RecipeRow
        {
            // Declared in another order than the columns: matching is by name, not position.
            public string Name { get; set; }
            public uint Id { get; set; }
            public float CastingTime { get; set; }
            public bool DefaultLearned { get; set; }
            public TestKind RecipeType { get; set; }
            public ulong ItemDefinitionId { get; set; }

            [ClientColumn("PARAM_1", Optional = true)]
            public int? FirstParam { get; set; }

            [ClientColumnIgnore]
            public string ServerNote { get; set; } = "kept";

            /// <summary>Get-only: not a column.</summary>
            public string Label => $"{Id}:{Name}";
        }

        [ClientTable("TestLenient.txt", Lenient = true)]
        public sealed class LenientRow
        {
            public uint Id { get; set; }
            public float Value { get; set; }
            public string Text { get; set; } = "";
        }

        public sealed class MissingColumnRow
        {
            public uint Id { get; set; }
            public uint NotThere { get; set; }
        }

        public sealed class QualifiedRow
        {
            public uint Id { get; set; }
            public uint NameId { get; set; }

            [ClientColumn("REF_TYPE.TYPE_NAME")]
            public string TypeName { get; set; }
        }

        private const string Recipes =
            "#*ID^NAME^SORT_ORDER^ITEM_DEFINITION_ID^CASTING_TIME^DEFAULT_LEARNED^RECIPE_TYPE^\r\n" +
            "17^First Recipe^20100^1919^0.25^1^3^\r\n" +
            "\r\n" +
            "# a comment line\r\n" +
            "5^Second^20101^18446744073709551615^2.8^0^0^extra^cells\r\n" +
            "17^Duplicate id^1^1^1^1^0^\r\n";

        [Theory]
        [InlineData("Id", "ID")]
        [InlineData("SortOrder", "SORT_ORDER")]
        [InlineData("ItemDefinitionId", "ITEM_DEFINITION_ID")]
        [InlineData("NPCId", "NPC_ID")]
        [InlineData("Param1", "PARAM1")]
        [InlineData("ImageSetId", "IMAGE_SET_ID")]
        public void PropertyNames_BecomeUpperSnakeCaseColumns(string property, string column)
            => Assert.Equal(column, ClientTableNames.ToColumnName(property));

        [Fact]
        public void TheHeader_GivesNames_AndTheKeyColumn()
        {
            ClientTableHeader header = ClientTableHeader.Parse("#*ID^SORT_ORDER^NAME_ID^");
            Assert.Equal(new[] { "ID", "SORT_ORDER", "NAME_ID" }, header.Columns.ToArray());
            Assert.Equal(0, header.KeyColumn);
            Assert.Equal(2, header.IndexOf("NAME_ID"));
            Assert.Equal(-1, header.IndexOf("MISSING"));

            header = ClientTableHeader.Parse("#TYPE_NAME^*ID^PARAM1^");
            Assert.Equal(1, header.KeyColumn);
            Assert.Equal(-1, ClientTableHeader.Parse("#ID^NAME").KeyColumn);

            header = ClientTableHeader.Parse("#REF_TYPE.TYPE_NAME^*ABILITY_EX.ID^ABILITY_EX.NAME_ID^");
            Assert.Equal(new[] { "REF_TYPE.TYPE_NAME", "ABILITY_EX.ID", "ABILITY_EX.NAME_ID" }, header.Columns.ToArray());
            Assert.Equal(1, header.IndexOf("ID"));                 // by the part after the last '.'
            Assert.Equal(2, header.IndexOf("ABILITY_EX.NAME_ID"));  // or in full
            Assert.Throws<ClientTableException>(() => ClientTableHeader.Parse("#A.ID^B.ID^").IndexOf("ID"));
            Assert.Throws<ClientTableException>(() => ClientTableHeader.Parse("ID^NAME^"));
        }

        [Fact]
        public void Rows_AreReadByColumnName_InFileOrder()
        {
            ClientTable<RecipeRow> table = ClientTable<RecipeRow>.Parse(Recipes, "TestRecipes.txt");
            Assert.Equal(3, table.Count);
            Assert.Equal(new uint[] { 17, 5, 17 }, table.Rows.Select(r => r.Id).ToArray());
            RecipeRow first = table.Rows[0];
            Assert.Equal("First Recipe", first.Name);
            Assert.Equal(0.25f, first.CastingTime);
            Assert.True(first.DefaultLearned);
            Assert.Equal(TestKind.Gun, first.RecipeType);
            Assert.Equal(1919ul, first.ItemDefinitionId);
            Assert.Null(first.FirstParam);                         // optional column, not in this header
            Assert.Equal("kept", first.ServerNote);                // ignored property keeps its value
            RecipeRow second = table.Rows[1];
            Assert.Equal(ulong.MaxValue, second.ItemDefinitionId);
            Assert.Equal(2.8f, second.CastingTime);
            Assert.False(second.DefaultLearned);
            Assert.Equal("TestRecipes.txt", table.FileName);
            Assert.Equal(0, table.Header.KeyColumn);
        }

        [Fact]
        public void Numbers_AreInvariant_OnACommaDecimalMachine()
        {
            CultureInfo saved = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
                ClientTable<RecipeRow> table = ClientTable<RecipeRow>.Parse(Recipes);
                Assert.Equal(2.8f, table.Rows[1].CastingTime);     // not 28
            }
            finally
            {
                CultureInfo.CurrentCulture = saved;
            }
        }

        [Fact]
        public void KeyLookups_TakeTheFirstRowWithTheKey()
        {
            ClientTable<RecipeRow> table = ClientTable<RecipeRow>.Parse(Recipes);
            Assert.Equal("First Recipe", table.Get(17).Name);
            Assert.True(table.TryGet(5, out RecipeRow row) && row.Name == "Second");
            Assert.Null(table.Get(99));
            Assert.Throws<ClientTableException>(() => ClientTable<LenientRow>.Parse("#ID^VALUE^TEXT^\n1^2^x^").Get(1));
        }

        [Fact]
        public void AnOptionalColumn_IsReadWhenPresent_AndAnEmptyNullableCellIsNull()
        {
            ClientTable<RecipeRow> table = ClientTable<RecipeRow>.Parse(
                "#ID^NAME^ITEM_DEFINITION_ID^CASTING_TIME^DEFAULT_LEARNED^RECIPE_TYPE^PARAM_1^\n1^a^0^0^0^0^-7^\n2^b^0^0^0^0^^\n");
            Assert.Equal(-7, table.Rows[0].FirstParam);
            Assert.Null(table.Rows[1].FirstParam);
        }

        [Fact]
        public void AMissingColumn_IsAnError_ThatNamesIt()
        {
            ClientTableException e = Assert.Throws<ClientTableException>(() => ClientTable<MissingColumnRow>.Parse("#ID^OTHER^\n1^2^\n", "Some.txt"));
            Assert.Contains("NOT_THERE (MissingColumnRow.NotThere)", e.Message);
            Assert.Contains("Some.txt", e.Message);
        }

        [Fact]
        public void QualifiedColumns_AreFoundByShortOrFullName()
        {
            ClientTable<QualifiedRow> table = ClientTable<QualifiedRow>.Parse("#REF_TYPE.TYPE_NAME^*ABILITY_EX.ID^ABILITY_EX.NAME_ID^\nMelee^12^345^\n");
            QualifiedRow row = Assert.Single(table.Rows);
            Assert.Equal(12u, row.Id);
            Assert.Equal(345u, row.NameId);
            Assert.Equal("Melee", row.TypeName);
        }

        [Theory]
        [InlineData("1^abc^x^", "line 2, column VALUE: 'abc' is not a Single")]
        [InlineData("-1^0^x^", "line 2, column ID: '-1' is not a UInt32")]
        [InlineData("1^^x^", "line 2, column VALUE: '' is not a Single")]
        [InlineData("1", "line 2: no cell for column VALUE")]
        public void Strict_ABadCell_IsAnError_WithLineAndColumn(string row, string reason)
        {
            ClientTableException e = Assert.Throws<ClientTableException>(() => ClientTable<StrictRow>.Parse("#ID^VALUE^TEXT^\n" + row + "\n", "Strict.txt"));
            Assert.Contains(reason, e.Message);
            Assert.Contains("Strict.txt", e.Message);
        }

        public sealed class StrictRow
        {
            public uint Id { get; set; }
            public float Value { get; set; }
            public string Text { get; set; }
        }

        [Fact]
        public void Lenient_ABadCellOrAShortRow_GivesTheDefault()
        {
            ClientTable<LenientRow> table = ClientTable<LenientRow>.Parse("#ID^VALUE^TEXT^\n7^abc^x^\n8\n^1.5^\n");
            Assert.Equal(3, table.Count);
            Assert.Equal(7u, table.Rows[0].Id);
            Assert.Equal(0f, table.Rows[0].Value);
            Assert.Equal("x", table.Rows[0].Text);
            Assert.Equal(8u, table.Rows[1].Id);
            Assert.Equal("", table.Rows[1].Text);
            Assert.Equal(0u, table.Rows[2].Id);
            Assert.Equal(1.5f, table.Rows[2].Value);
        }

        [Fact]
        public void ATable_IsLoadedFromAFolder_ByItsDeclaredFileName()
        {
            string folder = Path.Combine(Path.GetTempPath(), "lmemu-clienttable-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(Path.Combine(folder, "TestRecipes.txt"), "﻿" + Recipes, new UTF8Encoding(false));   // a BOM is not part of the header
                ClientTable<RecipeRow> table = ClientTable<RecipeRow>.Load(folder);
                Assert.Equal(3, table.Count);
                Assert.Equal("TestRecipes.txt", ClientTable<RecipeRow>.DeclaredFileName);
                Assert.Contains("not found", Assert.Throws<ClientTableException>(() => ClientTable<RecipeRow>.Load(folder, "Missing.txt")).Message);
                Assert.Throws<ClientTableException>(() => ClientTable<StrictRow>.Load(folder));   // no [ClientTable]
            }
            finally
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }
}

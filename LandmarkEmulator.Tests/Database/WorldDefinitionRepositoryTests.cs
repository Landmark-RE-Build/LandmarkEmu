using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Storage;
using MySqlConnector;

namespace LandmarkEmulator.Tests.Database
{
    /// <summary>
    /// <see cref="WorldDefinitionRepository.Save"/> on the world context the server really builds: the MySQL provider
    /// (Pomelo) with the retrying execution strategy that every server context has (<c>EnableRetryOnFailure</c> in
    /// <c>LandmarkEmulator.Database/Extensions.cs</c>). That strategy refuses a transaction the caller opened outside
    /// it ("'MySqlRetryingExecutionStrategy' does not support user-initiated transactions"): the first query inside
    /// such a transaction throws. The in-memory repository the definition tests use cannot show this; a rehearsal of the
    /// database split on a copy of real databases found that <c>Definitions:Source=Database</c> failed at start because
    /// of it.
    ///
    /// <para>No database: the context runs on <see cref="FakeConnection"/>, an ADO.NET connection that answers every
    /// query with no rows (with as many columns as it selects), counts the rows an insert writes, fills in the columns
    /// an insert reads back (the tables' defaults, new ids), and records each command with the transaction it ran in.
    /// The provider, its SQL, the execution strategy and EF Core's transaction handling are the real ones.</para>
    /// </summary>
    public class WorldDefinitionRepositoryTests
    {
        private const string Kind = "test.kind";

        /// <summary>One recorded command: its SQL and the transaction it ran in (0 = none).</summary>
        private sealed record Command(string Sql, int Transaction);

        /// <summary>A transaction of <see cref="FakeConnection"/>; logs how it ended.</summary>
        private sealed class FakeTransaction : DbTransaction
        {
            private readonly FakeConnection connection;
            private bool ended;

            public FakeTransaction(FakeConnection connection, IsolationLevel level, int id)
            {
                this.connection = connection;
                IsolationLevel = level;
                Id = id;
            }

            public int Id { get; }
            public override IsolationLevel IsolationLevel { get; }
            protected override DbConnection DbConnection => connection;

            public override void Commit() => End("commit");
            public override void Rollback() => End("rollback");

            protected override void Dispose(bool disposing)
            {
                if (!ended)
                    End("rollback");
                base.Dispose(disposing);
            }

            private void End(string how)
            {
                ended = true;
                connection.Log.Add($"{how} {Id}");
            }
        }

        /// <summary>A command of <see cref="FakeConnection"/>.</summary>
        private sealed class FakeCommand : DbCommand
        {
            private readonly FakeConnection connection;
            // MySqlConnector's own parameter type and collection: the provider's type mappings configure MySqlParameters.
            private readonly MySqlCommand parameters = new();

            public FakeCommand(FakeConnection connection) => this.connection = connection;

            public override string CommandText { get; set; } = "";
            public override int CommandTimeout { get; set; }
            public override CommandType CommandType { get; set; }
            public override bool DesignTimeVisible { get; set; }
            public override UpdateRowSource UpdatedRowSource { get; set; }
            protected override DbConnection DbConnection { get; set; }
            protected override DbTransaction DbTransaction { get; set; }
            protected override DbParameterCollection DbParameterCollection => parameters.Parameters;

            public override void Cancel()
            {
            }

            public override void Prepare()
            {
            }

            protected override DbParameter CreateDbParameter() => new MySqlParameter();

            public override int ExecuteNonQuery() => Run();

            public override object ExecuteScalar()
            {
                Run();
                return null;
            }

            protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
                => new FakeReader(Results(CommandText), Run());

            /// <summary>
            /// The result sets of a command, one per statement that returns rows: a query (<c>SELECT ... FROM</c>) gets
            /// no rows, with as many columns as it selects (EF Core checks the count); a <c>SELECT ROW_COUNT()</c> after
            /// a write gets 1.
            /// </summary>
            private DataSet Results(string sql)
            {
                var results = new DataSet();
                foreach (string statement in sql.Split(';').Select(s => s.Trim()).Where(s => s.Length > 0))
                {
                    if (Regex.IsMatch(statement, @"^SELECT\s+ROW_COUNT\(\)", RegexOptions.IgnoreCase))
                    {
                        DataTable count = results.Tables.Add();
                        count.Columns.Add("c0", typeof(long));
                        count.Rows.Add(1L);
                        continue;
                    }
                    Match returning = Regex.Match(statement, @"^INSERT INTO .*\sRETURNING\s+(.*)$", RegexOptions.Singleline);
                    if (returning.Success)
                    {
                        // The columns the database fills in (defaults, generated ids): one row per inserted row.
                        DataTable generated = results.Tables.Add();
                        string[] columns = returning.Groups[1].Value.Split(',').Select(c => c.Trim().Trim('`')).ToArray();
                        foreach (string column in columns)
                            generated.Columns.Add(column, column == "id" ? typeof(ulong) : StoreDefault(column).GetType());
                        for (int row = 0; row < RowsInserted(statement); row++)
                            generated.Rows.Add(columns.Select(StoreDefault).ToArray());
                        continue;
                    }
                    Match select = Regex.Match(statement, @"^SELECT\s+(.*?)\s+FROM\s", RegexOptions.Singleline);
                    if (!select.Success)
                        continue;
                    DataTable rows = results.Tables.Add();
                    for (int i = 0; i < select.Groups[1].Value.Split(',').Length; i++)
                        rows.Columns.Add($"c{i}", typeof(object));
                }
                return results;
            }

            /// <summary>
            /// What the database fills in for a column an insert leaves out: the definition tables' defaults
            /// (Database.World/Configurations) and a new id for definition_history.id.
            /// </summary>
            private object StoreDefault(string column) => column switch
            {
                "id" => ++connection.LastId,
                "editable" => true,
                "conflict" => false,
                "state" => DefinitionRowState.Baseline,
                "defKey" or "baselineVersion" or "baselineHash" or "updatedBy" or "changedBy" or "action" => "",
                _ => throw new InvalidOperationException($"fake: no store default for the column {column}"),
            };

            /// <summary>Records the command (and fails it when the connection says so); returns the rows it inserts.</summary>
            private int Run()
            {
                string sql = CommandText.Trim();
                connection.Commands.Add(new Command(sql, (DbTransaction as FakeTransaction)?.Id ?? 0));
                if (connection.FailOnce != null && connection.FailOnce(sql))
                {
                    connection.FailOnce = null;
                    connection.Log.Add("timeout");
                    // A transient error for the provider's strategy (MySqlTransientExceptionDetector retries on it).
                    throw new TimeoutException("fake: the connection timed out");
                }
                return RowsInserted(sql);
            }
        }

        /// <summary>
        /// The rows the INSERT statements of <paramref name="sql"/> write (into <paramref name="table"/> only, when
        /// given): one per <c>(@p...</c> value tuple (EF Core writes every value as a parameter, several rows of a table
        /// in one statement).
        /// </summary>
        private static int RowsInserted(string sql, string table = null)
            => sql.Split(';').Select(s => s.Trim())
                .Where(s => s.StartsWith("INSERT INTO ", StringComparison.Ordinal)
                    && (table == null || s.StartsWith($"INSERT INTO `{table}` ", StringComparison.Ordinal)))
                .Sum(s => Regex.Matches(s, @"\(\s*@p\d+").Count);

        /// <summary>
        /// A reader over <see cref="DataSet"/> result sets that reports the rows a write affected
        /// (<see cref="DataTableReader"/> always says 0; EF Core compares the count with the rows it wrote).
        /// </summary>
        private sealed class FakeReader : DbDataReader
        {
            private readonly DataTableReader inner;
            private readonly int affected;

            public FakeReader(DataSet results, int affected)
            {
                // A DataTableReader needs at least one table; a command without result sets gets an empty one.
                if (results.Tables.Count == 0)
                    results.Tables.Add();
                inner = results.CreateDataReader();
                this.affected = affected;
            }

            public override int RecordsAffected => affected;
            public override int Depth => inner.Depth;
            public override int FieldCount => inner.FieldCount;
            public override bool HasRows => inner.HasRows;
            public override bool IsClosed => inner.IsClosed;
            public override object this[int ordinal] => inner[ordinal];
            public override object this[string name] => inner[name];
            public override bool GetBoolean(int ordinal) => inner.GetBoolean(ordinal);
            public override byte GetByte(int ordinal) => inner.GetByte(ordinal);
            public override long GetBytes(int ordinal, long dataOffset, byte[] buffer, int bufferOffset, int length)
                => inner.GetBytes(ordinal, dataOffset, buffer, bufferOffset, length);
            public override char GetChar(int ordinal) => inner.GetChar(ordinal);
            public override long GetChars(int ordinal, long dataOffset, char[] buffer, int bufferOffset, int length)
                => inner.GetChars(ordinal, dataOffset, buffer, bufferOffset, length);
            public override string GetDataTypeName(int ordinal) => inner.GetDataTypeName(ordinal);
            public override DateTime GetDateTime(int ordinal) => inner.GetDateTime(ordinal);
            public override decimal GetDecimal(int ordinal) => inner.GetDecimal(ordinal);
            public override double GetDouble(int ordinal) => inner.GetDouble(ordinal);
            public override IEnumerator GetEnumerator() => inner.GetEnumerator();
            public override Type GetFieldType(int ordinal) => inner.GetFieldType(ordinal);
            public override float GetFloat(int ordinal) => inner.GetFloat(ordinal);
            public override Guid GetGuid(int ordinal) => inner.GetGuid(ordinal);
            public override short GetInt16(int ordinal) => inner.GetInt16(ordinal);
            public override int GetInt32(int ordinal) => inner.GetInt32(ordinal);
            public override long GetInt64(int ordinal) => inner.GetInt64(ordinal);
            public override string GetName(int ordinal) => inner.GetName(ordinal);
            public override int GetOrdinal(string name) => inner.GetOrdinal(name);
            public override string GetString(int ordinal) => inner.GetString(ordinal);
            public override object GetValue(int ordinal) => inner.GetValue(ordinal);
            public override int GetValues(object[] values) => inner.GetValues(values);
            public override bool IsDBNull(int ordinal) => inner.IsDBNull(ordinal);
            public override bool NextResult() => inner.NextResult();
            public override bool Read() => inner.Read();

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                    inner.Dispose();
                base.Dispose(disposing);
            }
        }

        /// <summary>An ADO.NET connection without a server (see the class summary).</summary>
        private sealed class FakeConnection : DbConnection
        {
            private ConnectionState state = ConnectionState.Closed;
            private int transactions;

            /// <summary>Every command run on this connection, in order.</summary>
            public readonly List<Command> Commands = new();

            /// <summary>Transactions begun and how they ended ("begin 1", "commit 1", "rollback 1", "timeout").</summary>
            public readonly List<string> Log = new();

            /// <summary>The last id the fake database generated (definition_history.id).</summary>
            public ulong LastId;

            /// <summary>When set, the first command whose SQL it accepts fails with a transient error (then it is cleared).</summary>
            public Func<string, bool> FailOnce;

            public override string ConnectionString { get; set; } = "server=offline.invalid;database=lmemu_offline_repository_tests";
            public override string Database => "lmemu_offline_repository_tests";
            public override string DataSource => "offline.invalid";
            public override string ServerVersion => "11.4.0-MariaDB";
            public override ConnectionState State => state;

            public override void ChangeDatabase(string databaseName)
            {
            }

            public override void Open() => state = ConnectionState.Open;
            public override void Close() => state = ConnectionState.Closed;

            protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel)
            {
                var transaction = new FakeTransaction(this, isolationLevel, ++transactions);
                Log.Add($"begin {transaction.Id}");
                return transaction;
            }

            protected override DbCommand CreateDbCommand() => new FakeCommand(this);
        }

        /// <summary>
        /// A world context on <paramref name="connection"/> with the provider options the server uses
        /// (<c>Extensions.UseConfiguration</c>: <c>EnableRetryOnFailure(5, 10 s, null)</c>; the server version is the
        /// Docker stack's, as in <see cref="DatabaseOffline"/>). <see cref="ServerContexts_UseTheRetryingStrategy"/>
        /// checks that the server's own contexts do have that strategy.
        /// </summary>
        private static WorldContext Context(FakeConnection connection)
            => new(new DbContextOptionsBuilder<WorldContext>()
                .UseMySql(connection, DatabaseOffline.Version, b => b.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null))
                .Options);

        private static WorldDefinitionRepository Repository(FakeConnection connection)
            => new(() => Context(connection), "fake world database");

        /// <summary>A change of a kind that was never seeded: the kind row, two definitions and a history entry.</summary>
        private static DefinitionKindChange Change()
        {
            var at = new DateTime(2026, 11, 15, 12, 0, 0, DateTimeKind.Utc);
            var change = new DefinitionKindChange
            {
                Kind = new DefinitionKindModel
                {
                    Kind = Kind, SchemaVersion = 1, BaselineVersion = "1", BaselineHash = new string('a', 64), Envelope = "{}",
                    SeededAt = at, MergedAt = at, Editable = true,
                },
            };
            foreach (string key in new[] { "one", "two" })
                change.Rows.Add(new DefinitionModel
                {
                    Kind = Kind, DefKey = key, SortOrder = change.Rows.Count, Baseline = "{}", BaselineHash = new string('b', 64),
                    Patch = null, State = DefinitionRowState.Baseline, Conflict = true, SchemaVersion = 1, UpdatedBy = "test",
                    UpdatedAt = at,
                });
            change.History.Add(new DefinitionHistoryModel
            {
                Kind = Kind, DefKey = "", ChangedAt = at, ChangedBy = "test", Action = "seed", OldData = null, NewData = "{}",
            });
            return change;
        }

        private static string Describe(FakeConnection connection)
            => "log: " + string.Join(", ", connection.Log) + "\ncommands:\n"
                + string.Join("\n", connection.Commands.Select(c => $"  [{c.Transaction}] {c.Sql.Replace("\n", " ")}"));

        [Fact]
        public void ServerContexts_UseTheRetryingStrategy()
        {
            // The premise of the tests below: the world context the server builds (production OnConfiguring) retries on
            // failure, with the provider's MySQL strategy, the one that refuses user-initiated transactions.
            using DbContext context = DatabaseOffline.Create("World");
            IExecutionStrategy strategy = context.Database.CreateExecutionStrategy();
            Assert.True(strategy.RetriesOnFailure);
            Assert.Equal("MySqlRetryingExecutionStrategy", strategy.GetType().Name);
            using WorldContext fake = Context(new FakeConnection());
            Assert.Equal(strategy.GetType(), fake.Database.CreateExecutionStrategy().GetType());
        }

        [Fact]
        public void Save_RunsAsOneUnitInsideTheRetryingStrategy()
        {
            var connection = new FakeConnection();
            try
            {
                Repository(connection).Save(Change());
            }
            catch (Exception e)
            {
                Assert.Fail($"Save threw {e.GetType().Name}: {e.Message}\n{Describe(connection)}");
            }
            // One transaction, committed; every command (the two reads and the inserts) ran inside it.
            Assert.Equal(new[] { "begin 1", "commit 1" }, connection.Log.ToArray(), Describe(connection));
            Assert.NotEmpty(connection.Commands);
            Assert.All(connection.Commands, c => Assert.Equal(1, c.Transaction));
            Assert.Contains(connection.Commands, c => c.Sql.StartsWith("SELECT", StringComparison.Ordinal) && c.Sql.Contains("`definition_kind`"));
            Assert.Contains(connection.Commands, c => c.Sql.StartsWith("SELECT", StringComparison.Ordinal) && c.Sql.Contains("`definition`"));
            Assert.Equal(1, connection.Commands.Sum(c => RowsInserted(c.Sql, "definition_kind")), Describe(connection));
            Assert.Equal(2, connection.Commands.Sum(c => RowsInserted(c.Sql, "definition")), Describe(connection));
            Assert.Equal(1, connection.Commands.Sum(c => RowsInserted(c.Sql, "definition_history")), Describe(connection));
        }

        [Fact]
        public void Save_ATransientFailureRepeatsTheWholeUnit()
        {
            // The first insert times out (a transient error): the strategy rolls the transaction back and runs the whole
            // unit again in a new one, from the reads on, with nothing left over from the first attempt (the change
            // tracker is cleared, so the kind and its rows are added once, not twice).
            var connection = new FakeConnection { FailOnce = sql => sql.Contains("INSERT", StringComparison.Ordinal) };
            try
            {
                Repository(connection).Save(Change());
            }
            catch (Exception e)
            {
                Assert.Fail($"Save threw {e.GetType().Name}: {e.Message}\n{Describe(connection)}");
            }
            Assert.Equal(new[] { "begin 1", "timeout", "rollback 1", "begin 2", "commit 2" }, connection.Log.ToArray(), Describe(connection));
            Assert.Equal(2, connection.Commands.Count(c => c.Sql.StartsWith("SELECT", StringComparison.Ordinal) && c.Sql.Contains("`definition_kind`")));
            List<Command> second = connection.Commands.Where(c => c.Transaction == 2).ToList();
            Assert.Equal(connection.Commands.Count, connection.Commands.Count(c => c.Transaction is 1 or 2));
            Assert.Contains(second, c => c.Sql.StartsWith("SELECT", StringComparison.Ordinal) && c.Sql.Contains("`definition_kind`"));
            Assert.Contains(second, c => c.Sql.StartsWith("SELECT", StringComparison.Ordinal) && c.Sql.Contains("`definition`"));
            Assert.Equal(1, second.Sum(c => RowsInserted(c.Sql, "definition_kind")), Describe(connection));
            Assert.Equal(2, second.Sum(c => RowsInserted(c.Sql, "definition")), Describe(connection));
            Assert.Equal(1, second.Sum(c => RowsInserted(c.Sql, "definition_history")), Describe(connection));
        }
    }
}

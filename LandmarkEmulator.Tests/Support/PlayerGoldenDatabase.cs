namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// An <b>empty</b> MySQL database for the player goldens (Rules/Player*GoldenTests.cs), served in this test process on
    /// a loopback port, so the login code runs unchanged: <see cref="WorldSession.OnCharacterLogin"/>, SendSelf,
    /// ClientIsReady and <see cref="PlayerManager.Enter"/> read the character database synchronously (unlocks, learned
    /// recipes, action slots, palette slots, designs, guilds ...), and the stand-in every other test uses
    /// (<see cref="FakeWorld"/>'s database without a connection string) throws on the first such read.
    ///
    /// <para><b>Why a wire-level stand-in.</b> The rework's rule for these goldens is "tests only": no product seam may be
    /// added to swap the database (docs/refactor-plan.md, Phase 1). The server talks to MySQL through Entity Framework and
    /// the MySqlConnector driver, which only know a real server on a socket; no in-memory provider is part of the build.
    /// So this class is that socket: it speaks just enough of the MySQL client/server protocol (version 4.1 handshake,
    /// <c>COM_QUERY</c> text results) for the driver to connect and run its queries, and answers every query as an
    /// empty database would:</para>
    /// <list type="bullet">
    ///   <item>a <c>SELECT</c> returns no rows, except a plain aggregate (<c>COUNT</c>, <c>EXISTS</c>, <c>SUM</c> ...
    ///     without <c>GROUP BY</c>), which MySQL always answers with one row: <c>0</c> for COUNT / EXISTS / a
    ///     <c>COALESCE(…, 0)</c>, NULL for the others;</item>
    ///   <item><c>SET</c>, transaction statements and pings succeed;</item>
    ///   <item>every write (<c>INSERT</c>, <c>UPDATE</c>, <c>DELETE</c> ...) is refused with an error (1142, "command
    ///     denied"), which the driver reports as not transient, so Entity Framework does not retry it. The server's saves
    ///     therefore fail the way they fail in every other test (logged in the background, nothing stored), and the
    ///     database stays empty: every golden sees a character with nothing saved beyond its <see cref="CharacterModel"/>
    ///     (the row the gateway hands over at login) and its items.</item>
    /// </list>
    ///
    /// <para><b>Use.</b> <see cref="Use"/> points <c>DatabaseManager</c>'s character and auth databases (and
    /// <c>Db.World</c>, whose world tables are on the character connection here) at this server
    /// and returns a scope that puts the previous ones back. One server runs for the whole test process (started on first
    /// use, background threads), so the connection string, and with it the driver's cached server version
    /// (<c>Database/Extensions.cs</c>), is the same for every test. Connections are not pooled: each database context
    /// opens its own, as the server's contexts do.</para>
    ///
    /// <para>Not a general MySQL emulator: no prepared statements, no TLS, no data. Statements are split on top-level
    /// <c>;</c> (a multi-statement batch gets one answer per statement, the "more results" flag on all but the last).
    /// <see cref="Queries"/> keeps the last statements received, for a test that wants to know what was read.</para>
    /// </summary>
    public sealed class PlayerGoldenDatabase
    {
        private static readonly Lazy<PlayerGoldenDatabase> shared = new(() => new PlayerGoldenDatabase(), LazyThreadSafetyMode.ExecutionAndPublication);

        /// <summary>The process-wide server (started on first use).</summary>
        public static PlayerGoldenDatabase Shared => shared.Value;

        private readonly TcpListener listener;
        private int nextConnection;

        /// <summary>The loopback port the server listens on.</summary>
        public int Port { get; }

        /// <summary>A MySqlConnector connection string for this server (no pooling, no TLS, an empty password).</summary>
        public string ConnectionString
            => $"Server=127.0.0.1;Port={Port};Database=lmemu_test;User ID=test;Password=;Pooling=false;SslMode=None;"
                + "AllowPublicKeyRetrieval=true;Connection Timeout=5;Default Command Timeout=5";

        /// <summary>The newest statements received (oldest first; at most <see cref="QueryLog"/>), for diagnostics.</summary>
        public IReadOnlyList<string> Queries
        {
            get
            {
                lock (queries)
                    return queries.ToList();
            }
        }

        private const int QueryLog = 500;
        private readonly Queue<string> queries = new();

        private PlayerGoldenDatabase()
        {
            listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            Port = ((IPEndPoint)listener.LocalEndpoint).Port;
            new Thread(AcceptLoop) { IsBackground = true, Name = "PlayerGoldenDatabase accept" }.Start();
        }

        /// <summary>
        /// Points the server's character and auth databases at this empty database until the returned scope is disposed
        /// (then the previous ones, normally FakeWorld's unreachable one, are back).
        /// </summary>
        public static IDisposable Use()
        {
            PlayerGoldenDatabase server = Shared;
            var db = LandmarkEmulator.Shared.Database.DatabaseManager.Instance;
            object character = db.CharacterDatabase, auth = db.AuthDatabase;
            WorldDatabase world = Db.WorldForTests;
            var connection = new DatabaseConnectionString { Provider = DatabaseProvider.MySql, ConnectionString = server.ConnectionString };
            // Zone stays unset: the world data lives in the character database (WorldDatabase.SeparateWorld false).
            var config = new DatabaseConfig { Character = connection, Auth = connection };
            FakeWorld.SetProperty(db, "CharacterDatabase", new LandmarkEmulator.Database.Character.CharacterDatabase(config));
            FakeWorld.SetProperty(db, "AuthDatabase", new LandmarkEmulator.Database.Auth.AuthDatabase(config));
            Db.WorldForTests = new WorldDatabase(config);
            return new Scope(() =>
            {
                FakeWorld.SetProperty(db, "CharacterDatabase", character);
                FakeWorld.SetProperty(db, "AuthDatabase", auth);
                Db.WorldForTests = world;
            });
        }

        private sealed class Scope : IDisposable
        {
            private Action undo;
            public Scope(Action undo) => this.undo = undo;
            public void Dispose()
            {
                undo?.Invoke();
                undo = null;
            }
        }

        // ------------------------------------------------------------------------------------------------ connections

        private void AcceptLoop()
        {
            while (true)
            {
                TcpClient client;
                try
                {
                    client = listener.AcceptTcpClient();
                }
                catch (Exception)
                {
                    return;
                }
                int id = Interlocked.Increment(ref nextConnection);
                new Thread(() => Serve(client, id)) { IsBackground = true, Name = $"PlayerGoldenDatabase #{id}" }.Start();
            }
        }

        // Capability flags (MySQL protocol "Capabilities Flags"): long password, found rows, long flag, connect with
        // database, protocol 4.1, transactions, secure connection, multi statements, multi results, plugin auth.
        private const uint Capabilities = 0x0000_0001 | 0x0000_0002 | 0x0000_0004 | 0x0000_0008 | 0x0000_0200
            | 0x0000_2000 | 0x0000_8000 | 0x0001_0000 | 0x0002_0000 | 0x0008_0000;

        private const ushort StatusAutocommit = 0x0002, StatusMoreResults = 0x0008;

        private void Serve(TcpClient client, int id)
        {
            using (client)
            {
                try
                {
                    client.NoDelay = true;
                    NetworkStream stream = client.GetStream();
                    // Initial handshake (protocol 10), sequence 0; the client's handshake response is 1, our OK 2.
                    Write(stream, 0, Handshake(id));
                    if (Read(stream, out _) == null)
                        return;
                    Write(stream, 2, Ok(StatusAutocommit));
                    while (true)
                    {
                        byte[] command = Read(stream, out _);
                        if (command == null || command.Length == 0 || command[0] == 0x01)   // closed / COM_QUIT
                            return;
                        byte seq = 1;
                        if (command[0] != 0x03)
                            Note($"(command 0x{command[0]:X2})");
                        switch (command[0])
                        {
                            case 0x03:   // COM_QUERY
                                Query(stream, ref seq, Encoding.UTF8.GetString(command, 1, command.Length - 1));
                                break;
                            case 0x02:   // COM_INIT_DB
                            case 0x0E:   // COM_PING
                            case 0x1F:   // COM_RESET_CONNECTION
                                Write(stream, seq, Ok(StatusAutocommit));
                                break;
                            default:
                                Write(stream, seq, Error(1047, "08S01", $"command 0x{command[0]:X2} is not supported by the test database"));
                                break;
                        }
                    }
                }
                catch (IOException)
                {
                }
                catch (SocketException)
                {
                }
                catch (ObjectDisposedException)
                {
                }
            }
        }

        private static byte[] Handshake(int connectionId)
        {
            var p = new List<byte> { 0x0A };
            p.AddRange(Encoding.ASCII.GetBytes("8.0.36"));
            p.Add(0);
            p.AddRange(BitConverter.GetBytes(connectionId));
            p.AddRange(Encoding.ASCII.GetBytes("abcdefgh"));   // auth data part 1 (no password is checked)
            p.Add(0);
            p.AddRange(BitConverter.GetBytes((ushort)(Capabilities & 0xFFFF)));
            p.Add(45);   // utf8mb4_general_ci
            p.AddRange(BitConverter.GetBytes(StatusAutocommit));
            p.AddRange(BitConverter.GetBytes((ushort)(Capabilities >> 16)));
            p.Add(21);   // auth data length (8 + 13)
            p.AddRange(new byte[10]);
            p.AddRange(Encoding.ASCII.GetBytes("ijklmnopqrst"));   // auth data part 2
            p.Add(0);
            p.AddRange(Encoding.ASCII.GetBytes("mysql_native_password"));
            p.Add(0);
            return p.ToArray();
        }

        // ------------------------------------------------------------------------------------------------ queries

        private void Query(NetworkStream stream, ref byte seq, string text)
        {
            List<string> statements = Statements(text);
            if (statements.Count == 0)
                statements.Add("");
            for (int i = 0; i < statements.Count; i++)
            {
                string sql = statements[i];
                Note(sql);
                ushort status = (ushort)(StatusAutocommit | (i < statements.Count - 1 ? StatusMoreResults : 0));
                string verb = FirstWord(sql);
                if (verb == "SELECT")
                    SelectResult(stream, ref seq, sql, status);
                else if (verb is "" or "SET" or "START" or "BEGIN" or "COMMIT" or "ROLLBACK" or "SAVEPOINT" or "RELEASE" or "USE"
                    or "DO")
                    Write(stream, seq++, Ok(status));
                else
                {
                    // A write: refused, and the batch ends here (an error ends a multi-statement answer).
                    Write(stream, seq++, Error(1142, "42000", $"{verb} command denied: the test database is read-only and empty"));
                    return;
                }
            }
        }

        private void Note(string text)
        {
            lock (queries)
            {
                queries.Enqueue(text);
                while (queries.Count > QueryLog)
                    queries.Dequeue();
            }
        }

        /// <summary>An empty result with the statement's columns, or the one row of a plain aggregate.</summary>
        private static void SelectResult(NetworkStream stream, ref byte seq, string sql, ushort status)
        {
            List<string> columns = SelectList(sql);
            bool aggregate = columns.Count > 0 && columns.All(IsAggregate)
                && !Regex.IsMatch(sql, @"\bGROUP\s+BY\b", RegexOptions.IgnoreCase);
            Write(stream, seq++, LengthEncoded((ulong)Math.Max(1, columns.Count)));
            for (int c = 0; c < Math.Max(1, columns.Count); c++)
                Write(stream, seq++, ColumnDefinition($"c{c}", aggregate));
            Write(stream, seq++, Eof(StatusAutocommit));
            if (aggregate)
            {
                var row = new List<byte>();
                foreach (string column in columns)
                {
                    string value = AggregateOfEmpty(column);
                    if (value == null)
                        row.Add(0xFB);   // NULL
                    else
                        row.AddRange(LengthEncodedString(value));
                }
                Write(stream, seq++, row.ToArray());
            }
            Write(stream, seq++, Eof(status));
        }

        private static readonly Regex Aggregate = new(@"^\s*(\(\s*)*(COUNT|EXISTS|SUM|MAX|MIN|AVG|COALESCE)\s*\(", RegexOptions.IgnoreCase);

        private static bool IsAggregate(string column) => Aggregate.IsMatch(column);

        /// <summary>What an aggregate of no rows is: 0 for COUNT and EXISTS, the fallback of COALESCE(x, 0), else NULL.</summary>
        private static string AggregateOfEmpty(string column)
        {
            string c = column.TrimStart('(', ' ').ToUpperInvariant();
            if (c.StartsWith("COUNT") || c.StartsWith("EXISTS"))
                return "0";
            if (c.StartsWith("COALESCE"))
            {
                Match fallback = Regex.Match(column, @",\s*(-?[0-9.]+)\s*\)", RegexOptions.RightToLeft);
                return fallback.Success ? fallback.Groups[1].Value : null;
            }
            return null;
        }

        private static string FirstWord(string sql)
        {
            Match m = Regex.Match(sql, @"^\s*\(*\s*([A-Za-z]+)");
            return m.Success ? m.Groups[1].Value.ToUpperInvariant() : "";
        }

        /// <summary>The top-level items between SELECT and its FROM (or the end).</summary>
        private static List<string> SelectList(string sql)
        {
            int start = Regex.Match(sql, @"\bSELECT\b", RegexOptions.IgnoreCase).Index + "SELECT".Length;
            var items = new List<string>();
            var current = new StringBuilder();
            int depth = 0;
            char quote = '\0';
            for (int i = start; i < sql.Length; i++)
            {
                char ch = sql[i];
                if (quote != '\0')
                {
                    current.Append(ch);
                    if (ch == quote)
                        quote = '\0';
                    continue;
                }
                if (ch is '\'' or '"' or '`')
                {
                    quote = ch;
                    current.Append(ch);
                    continue;
                }
                if (ch == '(')
                    depth++;
                else if (ch == ')')
                    depth--;
                if (depth == 0 && ch == ',')
                {
                    items.Add(current.ToString().Trim());
                    current.Clear();
                    continue;
                }
                if (depth == 0 && char.IsWhiteSpace(ch) && Regex.IsMatch(sql.Substring(i), @"^\s+FROM\b", RegexOptions.IgnoreCase))
                    break;
                current.Append(ch);
            }
            if (current.ToString().Trim().Length > 0)
                items.Add(current.ToString().Trim());
            return items;
        }

        /// <summary>The statements of a batch, split on <c>;</c> outside quotes.</summary>
        private static List<string> Statements(string text)
        {
            var list = new List<string>();
            var current = new StringBuilder();
            char quote = '\0';
            foreach (char ch in text)
            {
                if (quote != '\0')
                {
                    if (ch == quote)
                        quote = '\0';
                }
                else if (ch is '\'' or '"' or '`')
                    quote = ch;
                else if (ch == ';')
                {
                    if (current.ToString().Trim().Length > 0)
                        list.Add(current.ToString().Trim());
                    current.Clear();
                    continue;
                }
                current.Append(ch);
            }
            if (current.ToString().Trim().Length > 0)
                list.Add(current.ToString().Trim());
            return list;
        }

        // ------------------------------------------------------------------------------------------------ packets

        private static byte[] Ok(ushort status)
        {
            var p = new List<byte> { 0x00, 0x00, 0x00 };   // header, affected rows 0, last insert id 0
            p.AddRange(BitConverter.GetBytes(status));
            p.AddRange(BitConverter.GetBytes((ushort)0));   // warnings
            return p.ToArray();
        }

        private static byte[] Eof(ushort status)
        {
            var p = new List<byte> { 0xFE, 0x00, 0x00 };   // header, warnings 0
            p.AddRange(BitConverter.GetBytes(status));
            return p.ToArray();
        }

        private static byte[] Error(ushort code, string state, string message)
        {
            var p = new List<byte> { 0xFF };
            p.AddRange(BitConverter.GetBytes(code));
            p.Add((byte)'#');
            p.AddRange(Encoding.ASCII.GetBytes(state));
            p.AddRange(Encoding.UTF8.GetBytes(message));
            return p.ToArray();
        }

        /// <summary>A column definition (protocol 4.1): text columns, or a signed 64-bit one for an aggregate.</summary>
        private static byte[] ColumnDefinition(string name, bool integer)
        {
            var p = new List<byte>();
            foreach (string part in new[] { "def", "", "", "", name, name })
                p.AddRange(LengthEncodedString(part));
            p.Add(0x0C);
            p.AddRange(BitConverter.GetBytes((ushort)(integer ? 63 : 45)));   // charset: binary / utf8mb4
            p.AddRange(BitConverter.GetBytes(integer ? 21u : 1024u));         // column length
            p.Add(integer ? (byte)0x08 : (byte)0xFD);                         // LONGLONG / VAR_STRING
            p.AddRange(BitConverter.GetBytes((ushort)0));                     // flags
            p.Add(0);                                                         // decimals
            p.AddRange(new byte[2]);
            return p.ToArray();
        }

        private static byte[] LengthEncoded(ulong value)
        {
            if (value < 251)
                return new[] { (byte)value };
            if (value < 0x1_0000)
                return new byte[] { 0xFC, (byte)value, (byte)(value >> 8) };
            if (value < 0x100_0000)
                return new byte[] { 0xFD, (byte)value, (byte)(value >> 8), (byte)(value >> 16) };
            return new byte[] { 0xFE }.Concat(BitConverter.GetBytes(value)).ToArray();
        }

        private static byte[] LengthEncodedString(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            return LengthEncoded((ulong)bytes.Length).Concat(bytes).ToArray();
        }

        private static void Write(Stream stream, byte seq, byte[] payload)
        {
            var header = new byte[] { (byte)payload.Length, (byte)(payload.Length >> 8), (byte)(payload.Length >> 16), seq };
            stream.Write(header);
            stream.Write(payload);
            stream.Flush();
        }

        /// <summary>One client packet's payload, or null when the connection closed.</summary>
        private static byte[] Read(Stream stream, out byte seq)
        {
            seq = 0;
            var header = new byte[4];
            if (!ReadExactly(stream, header))
                return null;
            int length = header[0] | header[1] << 8 | header[2] << 16;
            seq = header[3];
            var payload = new byte[length];
            return ReadExactly(stream, payload) ? payload : null;
        }

        private static bool ReadExactly(Stream stream, byte[] buffer)
        {
            int done = 0;
            while (done < buffer.Length)
            {
                int n = stream.Read(buffer, done, buffer.Length - done);
                if (n <= 0)
                    return false;
                done += n;
            }
            return true;
        }
    }
}

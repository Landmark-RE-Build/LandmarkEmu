// LoginGatewayGoldenTests.cs: the goldens of the login server's, the gateway's and their tunnels' packets (rewrite step
// W3.8, commit A: recorded on the code before those models got both Read and Write; docs/refactor-plan.md, "Packet
// models"). The step that converts them must leave every file under Golden/Login/ byte for byte as it is.
using LandmarkEmulator.AuthServer.Network.Message;
using LandmarkEmulator.Gateway.Network;
using LandmarkEmulator.Gateway.Network.Message.Model;
using LandmarkEmulator.Gateway.Network.Packets;
using LandmarkEmulator.GatewayServer;
using Newtonsoft.Json;
using AuthModel = LandmarkEmulator.AuthServer.Network.Message.Model;
using GatewayModel = LandmarkEmulator.Gateway.Network.Message.Model;

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// What the login server and the gateway put on the wire, and what they read:
    /// <list type="bullet">
    ///   <item><c>Golden/Login/Models.txt</c>: every message, record and tunnel-data model of the login server
    ///     (AuthServer: <c>[AuthMessage]</c>, <c>[TunnelData]</c> and their records) and of the gateway (Gateway:
    ///     <c>[GatewayMessage]</c>). A model the server writes (<see cref="IWritable"/> or <see cref="ITunnelData"/>):
    ///     the bytes of a populated instance (<see cref="Populator"/>, seed 1) and its size where it reports one. A model
    ///     the server only reads (and the tunnel data the client sends): a hand-made body of its layout and the JSON of
    ///     what it read from it.</item>
    ///   <item><c>Golden/Login/ReceiveTables.txt</c>: the model each receive table creates for each client opcode.</item>
    ///   <item><c>Golden/Login/Gateway.hex</c>: the gateway's own packets as the client gets them (gateway opcode byte
    ///     with the channel in its top three bits, then the body): its system lines through the tunnel (the
    ///     /gatewayprofiler answers), its command list, and the CharacterSelectSessionResponse 0xF7 answers of the
    ///     gateway (<see cref="GatewayClient.RelogAnswer"/>, as the zone packet it tunnels) and of the world channel
    ///     (<see cref="LandmarkEmulator.WorldChannel.Logout.Answer"/>, the packet it hands the gateway).</item>
    /// </list>
    /// </summary>
    public sealed class LoginGatewayGoldenTests
    {
        private static readonly Assembly AuthAssembly = typeof(AuthMessageAttribute).Assembly;
        private static readonly Assembly GatewayAssembly = typeof(GatewayMessageAttribute).Assembly;

        /// <summary>
        /// The hand-made bodies (each in its model's layout) of what the client sends: the models the server only read
        /// when this was recorded, and the tunnel data NameValidationRequest (whose Write wrote nothing then) and QueueCancel.
        /// </summary>
        private static readonly Dictionary<Type, byte[]> ReadBodies = new()
        {
            [typeof(AuthModel.CharacterCreateRequest)] = new Layout().U64(0x1122334455667788).U32(77).U8(3).U32(5).U32(2)
                .Str("Robin").U32(2).U32(1).U32(11).U32(21).U32(2).U32(12).U32(22).U32(31).Str("").U32(4).U32(1).U32(9).ToArray(),
            [typeof(AuthModel.CharacterCreateRequest9)] = new Layout().U64(0x8877665544332211).U32(55).U8(1).U32(6).U32(2)
                .Str("Marian").U32(1).U32(3).U32(13).U32(23).U32(32).ToArray(),
            [typeof(AuthModel.CharacterDeleteRequest)] = new Layout().U64(0x0102030405060708).ToArray(),
            [typeof(AuthModel.CharacterLoginRequest)] = new Layout().U64(0x7D20_0001).U64(93).U32(13).Str("en_us").U32(1033).U32(0).ToArray(),
            [typeof(AuthModel.CharacterSelectInfoRequest)] = Array.Empty<byte>(),
            [typeof(AuthModel.LoginRequest)] = new Layout().Str("session-key").Str("fingerprint").Str("en_us").Str("").Str("").Str("").ToArray(),
            [typeof(AuthModel.ServerListRequest)] = Array.Empty<byte>(),
            [typeof(GatewayModel.GatewayCommand)] = new Layout().U16(0x1E).U16(0x43).Str("gatewayprofiler").U32(1).Str("on").ToArray(),
            [typeof(GatewayModel.LoginRequest)] = new Layout().U64(0x7D20_0001).Str("ticket").Str("LandmarkClientProtocol_709").Str("0.695.0").ToArray(),
            [typeof(AuthModel.TunnelData.NameValidationRequest)] = new Layout().Str("Robin").Str("Hood").ToArray(),
            [typeof(AuthModel.TunnelData.QueueCancel)] = new Layout().U64(0x7D20_0001).ToArray(),
        };

        /// <summary>
        /// The message, record and tunnel-data models of the two assemblies, by full name (without "LandmarkEmulator.").
        /// A tunnel-data model whose layout is a model of another assembly (ArtData, the zone model ArtData 0x116 since
        /// rewrite step W3.2) lists that base's records too, under the tunnel model's name as they were recorded
        /// (<c>ArtData+ActorTintType</c>): they are still what the login tunnel writes.
        /// </summary>
        private static IEnumerable<(Type Type, string Name)> Models()
        {
            List<Type> own = AuthAssembly.GetTypes().Concat(GatewayAssembly.GetTypes())
                .Where(t => IsModel(t) && t.Namespace != null && t.Namespace.Contains(".Network.Message.Model", StringComparison.Ordinal))
                .ToList();
            IEnumerable<(Type Type, string Name)> lent = own
                .Where(t => typeof(ITunnelData).IsAssignableFrom(t) && t.BaseType != null && t.BaseType.Assembly != t.Assembly)
                .SelectMany(t => Records(t.BaseType!).Select(r => (r, r.FullName!.Replace(t.BaseType!.FullName!, t.FullName!, StringComparison.Ordinal))));
            return own.Select(t => (t, t.FullName!)).Concat(lent)
                .Select(m => (m.Item1, m.Item2.Replace("LandmarkEmulator.", "", StringComparison.Ordinal)))
                .OrderBy(m => m.Item2, StringComparer.Ordinal);
        }

        private static bool IsModel(Type t)
            => t.IsClass && !t.IsAbstract && !t.ContainsGenericParameters && t.GetConstructor(Type.EmptyTypes) != null
                && (typeof(IReadable).IsAssignableFrom(t) || typeof(IWritable).IsAssignableFrom(t) || typeof(ITunnelData).IsAssignableFrom(t));

        /// <summary>The record models nested in <paramref name="type"/>, at any depth.</summary>
        private static IEnumerable<Type> Records(Type type)
            => type.GetNestedTypes().SelectMany(n => Records(n).Prepend(n)).Where(IsModel);

        private static bool Writes(Type t) => typeof(IWritable).IsAssignableFrom(t) || typeof(ITunnelData).IsAssignableFrom(t);

        [Fact]
        public void Models_MatchTheGolden()
        {
            var text = new StringBuilder();
            foreach ((Type type, string name) in Models())
            {
                // The rows stay what they were when recorded (rewrite step W3.8 then gave the read-only models a Write and
                // the write-only ones a Read): a model with a hand-made body is one the client sends, recorded as read.
                if (ReadBodies.TryGetValue(type, out byte[] body))
                    text.Append($"R {name}: {Read(type, body)}\n");
                else
                {
                    Assert.True(Writes(type), $"{name} is read only: give it a body in ReadBodies");
                    text.Append($"W {name}: {Written(type)}\n");
                }
            }
            Golden.MatchText("Login/Models", text.ToString(),
                "Every login / gateway / tunnel model: W = a populated instance written (bytes, size), R = a hand-made body read (LoginGatewayGoldenTests).");
        }

        /// <summary>A populated instance's bytes (and its own size, where it has one), or the exception its Write throws.</summary>
        private static string Written(Type type)
        {
            object model = new Populator().Fill(Activator.CreateInstance(type)!);
            var writer = new GamePacketWriter();
            try
            {
                if (model is IWritable writable)
                    writable.Write(writer);
                else
                    ((ITunnelData)model).Write(writer);
            }
            catch (Exception e)
            {
                return $"throws {e.GetType().Name}";
            }
            byte[] bytes = writer.ToArray();
            string size = model switch
            {
                ITunnelData data => $" | size {data.GetSize()}",
                ISize sized => $" | size {sized.GetSize()}",
                // A record lent by another assembly's model (ArtData's, IZoneRecord since rewrite step W3.2) keeps the
                // tunnel record's public GetSize without the interface: its size is shown as it was recorded.
                _ when type.Assembly != AuthAssembly && type.Assembly != GatewayAssembly
                    && type.GetMethod("GetSize", Type.EmptyTypes) is MethodInfo getSize && getSize.ReturnType == typeof(uint)
                    => $" | size {getSize.Invoke(model, null)}",
                _ => "",
            };
            return $"{bytes.Length} bytes{size} | {Wire.Show(bytes)}";
        }

        /// <summary>What a read-only model reads from <paramref name="body"/>: its public properties as JSON, and the bytes left.</summary>
        private static string Read(Type type, byte[] body)
        {
            object model = Activator.CreateInstance(type)!;
            var reader = new GamePacketReader(body);
            try
            {
                if (model is IReadable readable)
                    readable.Read(reader);
                else
                    ((ITunnelData)model).Read(reader);
            }
            catch (Exception e)
            {
                return $"{Wire.Show(body)} -> throws {e.GetType().Name}";
            }
            return $"{Wire.Show(body)} -> {JsonConvert.SerializeObject(model)} | left {reader.BytesRemaining}";
        }

        /// <summary>
        /// The receive tables (<c>Golden/Login/ReceiveTables.txt</c>): which model the login server (both login protocols)
        /// and the gateway create for each client opcode, from fresh managers. Giving a model the other direction must not
        /// put it in a table it was not in.
        /// </summary>
        [Fact]
        public void ReceiveTables_MatchTheGolden()
        {
            var text = new StringBuilder();
            object auth = Activator.CreateInstance(typeof(AuthMessageManager), nonPublic: true)!;
            typeof(AuthMessageManager).GetMethod("Initialise")!.Invoke(auth, null);
            foreach (string table in new[] { "clientMessageFactoriesLogin9", "clientMessageFactoriesLogin10" })
                Table(text, $"auth {table}", typeof(AuthMessageManager).GetField(table, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(auth)!);
            object gateway = Activator.CreateInstance(typeof(GatewayMessageManager), nonPublic: true)!;
            typeof(GatewayMessageManager).GetMethod("Initialise")!.Invoke(gateway, null);
            Table(text, "gateway clientMessageFactories",
                typeof(GatewayMessageManager).GetField("clientMessageFactories", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(gateway)!);
            Golden.MatchText("Login/ReceiveTables", text.ToString(),
                "The login server's and the gateway's receive tables: opcode -> the model created for it (LoginGatewayGoldenTests).");
        }

        /// <summary>One table's rows, by opcode: <c>table opcode -> model</c> (each factory is called once to name its model).</summary>
        private static void Table(StringBuilder text, string name, object table)
        {
            var rows = new List<(int Opcode, string Line)>();
            foreach (object entry in (IEnumerable)table)
            {
                object key = entry.GetType().GetProperty("Key")!.GetValue(entry)!;
                var factory = (Delegate)entry.GetType().GetProperty("Value")!.GetValue(entry)!;
                rows.Add((Convert.ToInt32(key), $"{name} {key}(0x{Convert.ToInt32(key):X2}) -> {factory.DynamicInvoke()!.GetType().FullName!.Replace("LandmarkEmulator.", "", StringComparison.Ordinal)}"));
            }
            foreach ((int _, string line) in rows.OrderBy(r => r.Opcode))
                text.Append(line).Append('\n');
        }

        /// <summary>A gateway session whose queued packets the test can take (its own packets go nowhere else).</summary>
        private sealed class ProbeGateway : GatewaySession
        {
            public ProbeGateway() : base(Convert.ToBase64String(new byte[16])) { }

            public void CommandList() => SendGatewayCommandList();

            /// <summary>The packets queued so far, as the gateway writes them (opcode | channel &lt;&lt; 5, body).</summary>
            public List<byte[]> Drain()
            {
                var queue = (ConcurrentQueue<GatewayPacket>)typeof(GatewaySession)
                    .GetField("outgoingPackets", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(this)!;
                var packets = new List<byte[]>();
                while (queue.TryDequeue(out GatewayPacket packet))
                    packets.Add(new[] { (byte)((int)packet.Opcode | (int)packet.Channel << 5) }.Concat(packet.Data).ToArray());
                return packets;
            }
        }

        private static readonly object ManagerLock = new();

        /// <summary>The gateway's message table, which its sends look their opcodes up in (built once, as at start-up).</summary>
        private static void EnsureGatewayTable()
        {
            lock (ManagerLock)
            {
                FieldInfo opcodes = typeof(GatewayMessageManager).GetField("serverMessageOpcodes", BindingFlags.Instance | BindingFlags.NonPublic)!;
                if (opcodes.GetValue(GatewayMessageManager.Instance) == null)
                    GatewayMessageManager.Instance.Initialise();
            }
        }

        private static GatewayCommand Command(params string[] words)
        {
            var layout = new Layout().U16(0x1E).U16(0x43).Str(words[0]).U32((uint)(words.Length - 1));
            foreach (string argument in words.Skip(1))
                layout.Str(argument);
            return Wire.Read<GatewayCommand>(layout.ToArray()).Message;
        }

        /// <summary>The session keys of the 0xF7 answers: hex text as the login service makes them, empty, and non-ASCII.</summary>
        private static readonly string[] SessionKeys = { "R0123456789abcdef0123456789abcde", "", "kéy", "a\U0001F600b" };

        /// <summary>
        /// The world channel's 0xF7 answer writes the session key in ASCII, as it did by hand before Phase 4 and as the
        /// gateway always did (rewrite step W3.8; Phase 4 had made it the model's UTF-8): for every key, a non-ASCII one
        /// and a surrogate pair included, its packet is the gateway's, and an empty key is "ok" with an empty session.
        /// </summary>
        [Fact]
        public void WorldChannelAndGateway_SendTheSameAsciiAnswer()
        {
            foreach (string key in SessionKeys)
            {
                byte[] sent = null;
                LandmarkEmulator.WorldChannel.Logout.Answer(5, key, m =>
                {
                    sent = ((TunnelToExternal)m).Packet;
                    return true;
                });
                Assert.Equal(GatewayClient.RelogAnswer(key), sent);
            }
            Assert.Equal("k?y", CharacterSelectSessionResponse.Ascii("kéy").SessionId);
            Assert.False(CharacterSelectSessionResponse.Ascii(null).Success);
        }

        [Fact]
        public void GatewaySends_MatchTheGolden()
        {
            EnsureGatewayTable();
            var gateway = new ProbeGateway();
            gateway.HandleGatewayCommand(Command("gatewayprofiler", "on"));
            gateway.HandleGatewayCommand(Command("gatewayprofiler", "off"));
            gateway.HandleGatewayCommand(Command("gatewayprofiler", "dump"));
            gateway.HandleGatewayCommand(Command("gatewayprofiler"));
            gateway.HandleGatewayCommand(Command("other"));
            gateway.CommandList();
            var packets = gateway.Drain();

            // The 0xF7 answers: the gateway's (a zone packet it tunnels itself) for every key, the world channel's for the
            // keys the login service makes (hex text) and for "not ok".
            foreach (string key in SessionKeys)
                packets.Add(GatewayClient.RelogAnswer(key));
            foreach (string key in new[] { SessionKeys[0], null })
            {
                byte[] sent = null;
                LandmarkEmulator.WorldChannel.Logout.Answer(5, key, m =>
                {
                    sent = ((TunnelToExternal)m).Packet;
                    return true;
                });
                packets.Add(sent);
            }
            Golden.MatchPackets("Login/Gateway", packets,
                "The gateway's own packets (opcode | channel << 5, body), then the 0xF7 answers of the gateway and the world channel (LoginGatewayGoldenTests).");
        }
    }
}

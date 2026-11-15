// AreaDefinitionGoldenTests.cs: the send-site and request goldens of the AreaDefinition family (0xEA, u32 sub, both
// directions), recorded on the code before the family got its new-form models (rewrite Phase 4 lane L6, commit A of
// the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The AreaDefinition family (the Area Tool's trigger volumes, <see cref="AreaDefinitions"/>) as whole wire packets:
    /// <list type="bullet">
    ///   <item><c>Golden/Packets/AreaDefinition/World-SendAll-&lt;case&gt;.hex</c>: SetDefinitions (sub 1) of a landscape
    ///     without areas and with the areas two requests made.</item>
    ///   <item><c>World-Request-&lt;case&gt;.hex</c>: what both players on the landscape are sent (the requester's
    ///     packets, then the onlooker's) for each client request fed through the receive path: CreateTriggerAreaRequest
    ///     (7: off a site, an invalid box, a sphere, on the owner's site, with trailing bytes, short and empty),
    ///     UpdateDefinition (3: unknown area, a name change, a moved shape, no shapes, another player's), RemoveDefinition
    ///     (4: unknown, the owner's), TransferShape (2: unknown, the last shape of one area into another, a shape
    ///     the area does not have), and the prop hooks (a Linking Area prop saved, removed).</item>
    /// </list>
    /// The bodies are written by hand here (header after the u16 base: u32 sub, u64 data set, bool), so a change of the
    /// models never changes what the test feeds. Saves go to the stand-in database, which refuses them in the background.
    /// </summary>
    public sealed class AreaDefinitionGoldenTests
    {
        private const ulong Builder = 0xEA00_0001, Onlooker = 0xEA00_0002;

        /// <summary>A whole AreaDefinition packet: u16 0xEA, u32 sub, u64 data set 0, bool false, then <paramref name="body"/>.</summary>
        private static byte[] Packet(uint sub, Action<GamePacketWriter> body = null)
            => Wire.Write(w =>
            {
                w.Write((ushort)0xEA);
                w.Write(sub);
                w.Write(0ul);
                w.Write(false);
                body?.Invoke(w);
            });

        /// <summary>One shape record (85 bytes): ids, guid, type, min / max corners, rotation, the flag, the frame.</summary>
        private static void Shape(GamePacketWriter w, ulong guid, uint type, (double X, double Y, double Z) min,
            (double X, double Y, double Z) max, float yaw = 0)
        {
            w.Write(0u);
            w.Write(0u);
            w.Write(guid);
            w.Write(type);
            w.Write(min.X); w.Write(min.Y); w.Write(min.Z);
            w.Write(max.X); w.Write(max.Y); w.Write(max.Z);
            w.Write(0f); w.Write(yaw); w.Write(0f);
            w.Write(true);
            w.Write(0u);
        }

        /// <summary>One area record with the given shapes and no properties.</summary>
        private static void Area(GamePacketWriter w, ulong guid, string name, params Action<GamePacketWriter>[] shapes)
        {
            w.Write(0u);
            w.Write(guid);
            w.Write(name);
            w.Write(0u);
            w.Write(false);
            w.Write(true);
            w.Write(0u);
            w.Write((uint)shapes.Length);
            foreach (Action<GamePacketWriter> shape in shapes)
                shape(w);
            w.Write(0u);
            w.Write(0u); w.Write(0u); w.Write(0u); w.Write(0u);
        }

        private static readonly (double, double, double) Min = (10, 20, 30), Max = (14, 23, 32);

        private static Action<GamePacketWriter> Box(ulong guid, double shift = 0)
            => w => Shape(w, guid, 2, (10 + shift, 20, 30), (14 + shift, 23, 32));

        /// <summary>CreateTriggerAreaRequest (sub 7): one shape and the client's pending request id.</summary>
        private static byte[] Create(uint type = 2, (double, double, double)? max = null, uint request = 0x51, byte[] tail = null)
            => Packet(7, w =>
            {
                Shape(w, 0, type, Min, max ?? Max);
                w.Write(request);
                if (tail != null)
                    w.WriteBytes(tail);
            });

        private sealed class Scene : IDisposable
        {
            private readonly FakeWorld world = new(deterministic: true);
            private readonly IDisposable database = PlayerGoldenDatabase.Use();
            private readonly List<ClaimModel> claims = new();
            public readonly WorldSession Builder, Onlooker;

            public Scene(bool site = true)
            {
                Builder = Join(AreaDefinitionGoldenTests.Builder, "Builder");
                Onlooker = Join(AreaDefinitionGoldenTests.Onlooker, "Onlooker");
                if (site)
                    AddSite(AreaDefinitionGoldenTests.Builder);
            }

            private WorldSession Join(ulong guid, string name)
            {
                WorldSession s = world.Session(guid, name);
                s.Player.LoadingScreenDown = true;
                PlayerManager.PlayersForTests.Add(s.Player);
                return s;
            }

            /// <summary>A build site owned by <paramref name="owner"/> that covers every point of the players' landscape.</summary>
            private void AddSite(ulong owner)
            {
                var claim = new ClaimModel { Id = 0xEA01, ZoneId = Builder.Player.ZoneId, OwnerGuid = owner,
                    MinX = -1e9, MinY = -1e9, MinZ = -1e9, MaxX = 1e9, MaxY = 1e9, MaxZ = 1e9 };
                lock (Private.Field(typeof(Claims), "sync"))
                    ((List<ClaimModel>)Private.Field(typeof(Claims), "claims")).Add(claim);
                claims.Add(claim);
            }

            public void Dispose()
            {
                lock (Private.Field(typeof(Claims), "sync"))
                    foreach (ClaimModel claim in claims)
                        ((List<ClaimModel>)Private.Field(typeof(Claims), "claims")).Remove(claim);
                PlayerManager.PlayersForTests.Remove(Builder.Player);
                PlayerManager.PlayersForTests.Remove(Onlooker.Player);
                database.Dispose();
                world.Dispose();
            }

            /// <summary>Both players' packets: the builder's, then the onlooker's.</summary>
            public List<byte[]> Drain() => FakeWorld.Drain(Builder).Concat(FakeWorld.Drain(Onlooker)).ToList();
        }

        [Fact]
        public void World_SendAll_MatchesTheGolden()
        {
            using var scene = new Scene();
            AreaDefinitions.SendAll(scene.Builder.Player);
            Golden.MatchPackets("Packets/AreaDefinition/World-SendAll-Empty", FakeWorld.Drain(scene.Builder),
                "AreaDefinition 0xEA SetDefinitions (sub 1) of a landscape without areas (AreaDefinitionGoldenTests).");
            FakeWorld.Feed(scene.Builder, Create());
            FakeWorld.Feed(scene.Builder, Create(request: 0x52));
            scene.Drain();
            AreaDefinitions.SendAll(scene.Onlooker.Player);
            Golden.MatchPackets("Packets/AreaDefinition/World-SendAll-TwoAreas", FakeWorld.Drain(scene.Onlooker),
                "AreaDefinition 0xEA SetDefinitions (sub 1) with the two areas two requests made (AreaDefinitionGoldenTests).");
        }

        public static IEnumerable<object[]> Requests => new[]
        {
            "CreateNoSite", "CreateInvalid", "CreateSphere", "Create", "CreateTrailing", "CreateShort", "CreateEmpty",
            "UpdateUnknown", "UpdateName", "UpdateMoved", "UpdateNoShapes", "UpdateOther", "UpdateShort",
            "RemoveUnknown", "Remove", "RemoveEmpty",
            "TransferUnknown", "Transfer", "TransferMissingShape", "TransferShort",
            "PropSaved", "PropRemoved", "SaveUndoDetails", "Unknown", "NoSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void World_Request_MatchesTheGolden(string name)
        {
            using var scene = new Scene(site: name != "CreateNoSite");
            WorldSession builder = scene.Builder;
            void Made()
            {
                FakeWorld.Feed(builder, Create());
                scene.Drain();
            }
            void Unchecked(byte[] wire) => FakeWorld.FeedUnchecked(builder, wire);
            // Area and shape guids share one counter from 1: the first area made is 2 (its shape 1), the second 4 (shape 3).
            switch (name)
            {
                case "CreateNoSite":
                case "Create": FakeWorld.Feed(builder, Create()); break;
                case "CreateInvalid": FakeWorld.Feed(builder, Create(max: (10, 23, 32))); break;
                case "CreateSphere": FakeWorld.Feed(builder, Create(type: 1)); break;
                case "CreateTrailing": Unchecked(Create(tail: new byte[] { 1, 2, 3 })); break;
                case "CreateShort": Unchecked(Packet(7, w => w.Write(0u))); break;
                case "CreateEmpty": Unchecked(Wire.Write(w => { w.Write((ushort)0xEA); w.Write(7u); })); break;
                case "UpdateUnknown": FakeWorld.Feed(builder, Packet(3, w => { Area(w, 0x99, "Nowhere", Box(1)); w.Write(false); })); break;
                case "UpdateName":
                    Made();
                    FakeWorld.Feed(builder, Packet(3, w => { Area(w, 2, "Gate", Box(1)); w.Write(false); }));
                    break;
                case "UpdateMoved":
                    Made();
                    FakeWorld.Feed(builder, Packet(3, w => { Area(w, 2, "", Box(1, shift: 2), Box(0, shift: 6)); w.Write(false); }));
                    break;
                case "UpdateNoShapes":
                    Made();
                    FakeWorld.Feed(builder, Packet(3, w => { Area(w, 2, "Empty"); w.Write(false); }));
                    break;
                case "UpdateOther":
                    Made();
                    FakeWorld.Feed(scene.Onlooker, Packet(3, w => { Area(w, 2, "Mine now", Box(1)); w.Write(false); }));
                    break;
                case "UpdateShort": Unchecked(Packet(3, w => w.Write(0u))); break;
                case "RemoveUnknown": FakeWorld.Feed(builder, Packet(4, w => Area(w, 0x99, ""))); break;
                case "Remove":
                    Made();
                    FakeWorld.Feed(builder, Packet(4, w => Area(w, 2, "")));
                    break;
                case "RemoveEmpty": Unchecked(Wire.Write(w => { w.Write((ushort)0xEA); w.Write(4u); })); break;
                case "TransferUnknown":
                    FakeWorld.Feed(builder, Packet(2, w => { Area(w, 0x98, ""); Area(w, 0x99, ""); w.Write(1ul); }));
                    break;
                case "Transfer":
                    Made();
                    Made();
                    FakeWorld.Feed(builder, Packet(2, w => { Area(w, 2, ""); Area(w, 4, ""); w.Write(3ul); }));
                    break;
                case "TransferMissingShape":
                    Made();
                    Made();
                    FakeWorld.Feed(builder, Packet(2, w => { Area(w, 2, ""); Area(w, 4, ""); w.Write(0x77ul); }));
                    break;
                case "TransferShort": Unchecked(Packet(2, w => Area(w, 2, ""))); break;
                case "PropSaved":
                case "PropRemoved":
                {
                    Made();
                    ulong placed = Props.PlacedAll(null).Where(p => p.Zone == builder.Player.ZoneId).Select(p => p.Guid).FirstOrDefault();
                    Props.PlacedProp prop = placed != 0 ? Props.Find(placed) : null;
                    if (prop != null && name == "PropSaved")
                    {
                        prop.Spawn.Position = new Vector4(20, 21, 22, 1);
                        AreaDefinitions.PropSaved(prop);
                    }
                    else if (prop != null)
                        AreaDefinitions.PropRemoved(prop.Spawn.Guid);
                    break;
                }
                case "SaveUndoDetails": Unchecked(Packet(5)); break;
                case "Unknown": Unchecked(Packet(9, w => w.Write(1u))); break;
                case "NoSub": Unchecked(new byte[] { 0xEA, 0x00 }); break;
                default: throw new ArgumentException(name);
            }
            Golden.MatchPackets($"Packets/AreaDefinition/World-Request-{name}", scene.Drain(),
                $"What both players are sent for AreaDefinition 0xEA from the client, case {name} (AreaDefinitionGoldenTests).");
        }
    }
}

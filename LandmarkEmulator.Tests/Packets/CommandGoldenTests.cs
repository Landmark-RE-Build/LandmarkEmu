// CommandGoldenTests.cs: the send-site and request goldens of Command 0x1E (lane L13, Phase 5), recorded on the code
// before each sub group got its packet models (commit A of the per-family recipe, docs/packets/recipe.md). The sub
// sweep (Golden/Sweep/0x001E-CommandBase.txt) pins what the server does with empty, zero and 0xFF bodies of every
// sub; these pin well-formed requests and what the server sends on its own.
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// Command 0x1E as whole wire packets, one file per case under <c>Golden/Packets/Command/L13-*.hex</c>:
    /// <list type="bullet">
    ///   <item><c>L13-Social-Who</c>: the /who answer (WhoReply, sub 0x02) for every player, then for a filter that
    ///     finds nobody.</item>
    ///   <item><c>L13-Social-Bubble-&lt;who&gt;</c>: SetChatBubbleColor (sub 0x15) fed through the receive path, what the
    ///     sender and a player in the same zone are sent, the same colours again (no change), and the sender's own
    ///     colours on world entry (ChatBubbleColor.SendOwn).</item>
    ///   <item><c>L13-Social-Random-&lt;who&gt;</c>: /random (sub 0x5B) with a range, with a reversed range, with a short
    ///     body and with an over-long one, as the roller and a player in range see it (seeded random source).</item>
    ///   <item><c>L13-Social-Channels</c>: ChatChannelOff / On (subs 0x23 / 0x22) for General and for an unknown channel,
    ///     an empty body; nothing is sent, the membership is checked after each step.</item>
    ///   <item><c>L13-Social-Friends</c>: RemoveFriendRequest (sub 0x12) by name and by guid, ConfirmFriendResponse (sub
    ///     0x14) for no waiting request in both flag widths, and the friends-on-the-map request with trailing bytes,
    ///     from the empty character database: nothing is sent.</item>
    ///   <item><c>L13-Items-Interact</c>: InteractRequest (0x09), SelectPlayer (0x16), FreeInteractionNpc (0x17),
    ///     BuilderMode (0x5A) and InteractionItem (0x4C; the Build Site Flag answers with InteractionClaim 0x4D) fed through
    ///     the receive path.</item>
    ///   <item><c>L13-Items-Definition</c>: ItemDefinitionRequest (0x49) and its ItemDefinitionReply (0x4A).</item>
    ///   <item><c>L13-Items-Vault</c>: InteractionVault (0x50) when a vault prop is used (Vaults.Open).</item>
    ///   <item><c>L13-Items-ClientLua</c>: InteractionRunClientLua (0x53, ClientLua.Run).</item>
    ///   <item><c>L13-Session-Positions</c>: RequestPlayerPositions (0x24) and its reply (0x25).</item>
    ///   <item><c>L13-Session-Afk-&lt;who&gt;</c>: AFK (0x3B), HexPermissions (0x34) and ReportRendererDump (0x3F).</item>
    ///   <item><c>L13-Session-Commands</c>: CommandList (0x44), AddWorldCommand / AddZoneCommand (0x45 / 0x46),
    ///     StringCommand (0x43) and ExecuteCommand (0x47).</item>
    ///   <item><c>L13-Session-Teleport-&lt;who&gt;</c>: the teleport requests (0x51, 0x52, 0x3F6) from a player and an admin.</item>
    ///   <item><c>L13-Admin-&lt;sender&gt;-&lt;who&gt;</c>: the admin subs (0x3EA-0x500) from an admin and from a player, as the
    ///     sender and a player in the same zone see it.</item>
    /// </list>
    /// </summary>
    public sealed class CommandGoldenTests
    {
        private const ulong Ana = 0x7E13_0001, Ben = 0x7E13_0002, Cleo = 0x7E13_0003;

        // ------------------------------------------------------------------------------------------------ social

        [Fact]
        public void Social_Who_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession ana = world.Session(Ana, "Ana"), ben = world.Session(Ben, "Ben"), cleo = world.Session(Cleo, "Cleo");
            ana.CharacterForTests.ZoneId = 5;
            ben.CharacterForTests.ZoneId = 6;
            foreach (WorldSession s in new[] { ana, ben, cleo })
                PlayerManager.PlayersForTests.Add(s.Player);
            Who.Run(ana.Player, "");
            Who.Run(ana.Player, " e ");
            Who.Run(ana.Player, "nobody");
            Golden.MatchPackets("Packets/Command/L13-Social-Who", FakeWorld.Drain(ana),
                "WhoReply (Command 0x1E sub 0x02): every player, a filter, a filter that finds nobody (CommandGoldenTests).");
        }

        [Fact]
        public void Social_Bubble_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession ana = world.Session(Ana, "Ana"), ben = world.Session(Ben, "Ben"), cleo = world.Session(Cleo, "Cleo");
            ana.CharacterForTests.ZoneId = 5;
            ben.CharacterForTests.ZoneId = 5;
            cleo.CharacterForTests.ZoneId = 6;
            foreach (WorldSession s in new[] { ana, ben, cleo })
                PlayerManager.PlayersForTests.Add(s.Player);
            byte[] colours = Body(w => { w.Write(0x112233u); w.Write(0x445566u); w.Write(2u); w.Write(Ana); });
            FakeWorld.Feed(ana, CommandWire(0x15, colours));
            FakeWorld.Feed(ana, CommandWire(0x15, colours));                                   // the same again: nothing
            FakeWorld.Feed(ana, CommandWire(0x15, colours.Concat(new byte[] { 9, 9 }).ToArray())); // trailing bytes
            FakeWorld.Feed(ben, CommandWire(0x15, Body(w => { w.Write(1u); w.Write(2u); w.Write(3u); w.Write(0x55UL); })));
            ChatBubbleColor.SendOwn(ana.Player);
            ChatBubbleColor.SendOwn(cleo.Player);                                                     // the defaults: nothing
            foreach ((WorldSession s, string who) in new[] { (ana, "Ana"), (ben, "Ben"), (cleo, "Cleo") })
                Golden.MatchPackets($"Packets/Command/L13-Social-Bubble-{who}", FakeWorld.Drain(s),
                    $"SetChatBubbleColor (Command 0x1E sub 0x15) as {who} sees it: Ana's colours, again, with trailing bytes, "
                    + "Ben's, then Ana's and Cleo's own on entry (CommandGoldenTests).");
        }

        [Fact]
        public void Social_Random_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession ana = world.Session(Ana, "Ana"), ben = world.Session(Ben, "Ben");
            ana.CharacterForTests.ZoneId = 5;
            ben.CharacterForTests.ZoneId = 5;
            foreach (WorldSession s in new[] { ana, ben })
                PlayerManager.PlayersForTests.Add(s.Player);
            FakeWorld.Feed(ana, CommandWire(0x5B, Body(w => { w.Write(5u); w.Write(10u); })));
            FakeWorld.Feed(ana, CommandWire(0x5B, Body(w => { w.Write(30u); w.Write(20u); })));
            FakeWorld.Feed(ana, CommandWire(0x5B, Body(w => { w.Write(0u); w.Write(3u); })));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x5B, Body(w => w.Write(7u))));           // the end missing: 7-100
            FakeWorld.Feed(ana, CommandWire(0x5B, Body(w => { w.Write(1u); w.Write(6u); w.Write(0xABCDu); })));
            foreach ((WorldSession s, string who) in new[] { (ana, "Ana"), (ben, "Ben") })
                Golden.MatchPackets($"Packets/Command/L13-Social-Random-{who}", FakeWorld.Drain(s),
                    $"/random (Command 0x1E sub 0x5B) as {who} sees it: 5-10, 30-20, 0-3, a short body, an over-long body (CommandGoldenTests).");
        }

        [Fact]
        public void Social_Channels_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession ana = world.Session(Ana, "Ana");
            var lines = new List<string>();
            void Step(string what, ushort sub, byte[] body)
            {
                FakeWorld.FeedUnchecked(ana, CommandWire(sub, body));
                lines.Add($"{what}: member {PublicChannels.IsMember(ana.Player)}, sent {FakeWorld.Drain(ana).Count}");
            }
            Step("off General", 0x23, Body(w => w.Write(" general ")));
            Step("off General again", 0x23, Body(w => w.Write("General")));
            Step("on Unknown", 0x22, Body(w => w.Write("Unknown")));
            Step("on General, trailing", 0x22, Body(w => { w.Write("General"); w.Write(1u); }));
            Step("off, empty body", 0x23, Array.Empty<byte>());
            Golden.MatchText("Packets/Command/L13-Social-Channels", string.Join("\n", lines) + "\n",
                "ChatChannelOff / On (Command 0x1E subs 0x23 / 0x22): General, an unknown channel, an empty body (CommandGoldenTests).");
        }

        [Fact]
        public void Social_Friends_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            using IDisposable database = PlayerGoldenDatabase.Use();
            WorldSession ana = world.Session(Ana, "Ana");
            var packets = new List<byte[]>();
            FakeWorld.FeedUnchecked(ana, CommandWire(0x12, NameBlockBody("Nobody", "", 0)));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x12, NameBlockBody("", "", Ben)));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x14, Body(w => { w.Write(Ben); w.Write(1u); w.Write(0u); w.Write(0u); w.Write(0u); w.Write("Ben"); w.Write(""); })));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x14, Body(w => { w.Write(Ben); w.Write((byte)1); w.Write(0u); w.Write(0u); w.Write(0u); w.Write("Ben"); w.Write(""); })));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x14, Body(w => { w.Write(Ben); w.Write((byte)0); })));
            packets.AddRange(FakeWorld.Drain(ana));
            Golden.MatchPackets("Packets/Command/L13-Social-Friends", packets,
                "RemoveFriendRequest (0x12) by name and guid, ConfirmFriendResponse (0x14) for no waiting request, empty database (CommandGoldenTests).");
        }

        // ------------------------------------------------------------------------------------------------ interaction / items

        [Fact]
        public void Items_Interact_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            CharacterItemModel flag = FakeWorld.Item(Claims.BuildSiteFlagItem, 1), other = FakeWorld.Item(2, 1);
            WorldSession ana = world.Session(Ana, "Ana", flag, other);
            FakeWorld.FeedUnchecked(ana, CommandWire(0x09, Body(w => w.Write(0x7E13_FFFFUL))));                // nothing there
            FakeWorld.FeedUnchecked(ana, CommandWire(0x09, Body(w => { w.Write(0x7E13_FFFFUL); w.Write(7u); })));  // trailing bytes
            FakeWorld.FeedUnchecked(ana, CommandWire(0x16, Body(w => w.Write(Ben))));                            // SelectPlayer: no-op
            FakeWorld.FeedUnchecked(ana, CommandWire(0x17, Body(w => w.Write(Ben))));                            // FreeInteractionNpc
            FakeWorld.FeedUnchecked(ana, CommandWire(0x17, Array.Empty<byte>()));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x5A, new byte[] { 1 }));                                  // BuilderMode on
            FakeWorld.FeedUnchecked(ana, CommandWire(0x5A, new byte[] { 0, 9 }));                               // off, trailing
            FakeWorld.FeedUnchecked(ana, CommandWire(0x5A, Array.Empty<byte>()));                               // skipped
            FakeWorld.FeedUnchecked(ana, CommandWire(0x4C, Body(w => w.Write(0x7E13_FFFFUL))));                // not theirs
            FakeWorld.FeedUnchecked(ana, CommandWire(0x4C, Body(w => w.Write(other.Id))));                     // no use yet
            FakeWorld.FeedUnchecked(ana, CommandWire(0x4C, Body(w => w.Write(flag.Id))));                      // InteractionClaim 0x4D
            FakeWorld.FeedUnchecked(ana, CommandWire(0x4C, Body(w => { w.Write(flag.Id); w.Write((byte)3); })));
            Golden.MatchPackets("Packets/Command/L13-Items-Interact", FakeWorld.Drain(ana),
                "InteractRequest 0x09, SelectPlayer 0x16, FreeInteractionNpc 0x17, BuilderMode 0x5A and InteractionItem 0x4C "
                + "(the Build Site Flag: InteractionClaim 0x4D) fed through the receive path (CommandGoldenTests).");
        }

        [Fact]
        public void Items_Definition_MatchesTheGolden()
        {
            using var state = new DefinitionsStaticState(typeof(ItemDefinitionManager));
            using var world = new FakeWorld(deterministic: true);
            ItemDefinitionManager.Load(Defs.Items, Defs.ItemBlocks);
            WorldSession ana = world.Session(Ana, "Ana");
            FakeWorld.FeedUnchecked(ana, CommandWire(0x49, Body(w => w.Write(Claims.BuildSiteFlagItem))));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x49, Body(w => { w.Write(Claims.BuildSiteFlagItem); w.Write((ushort)5); })));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x49, Body(w => w.Write(0xFFFF_FFF0u))));                // unknown: nothing
            Golden.MatchPackets("Packets/Command/L13-Items-Definition", FakeWorld.Drain(ana),
                "ItemDefinitionRequest 0x49 answered with ItemDefinitionReply 0x4A: a known id, with trailing bytes, an unknown id (CommandGoldenTests).");
        }

        [Fact]
        public void Items_Vault_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession ana = world.Session(Ana, "Ana");
            const ulong Rustic = 0x7E13_0101, VoidOfBen = 0x7E13_0102, VoidOfAna = 0x7E13_0103;
            var placed = new List<Props.PlacedProp>
            {
                PlacedProps.PlaceOwned(Rustic, 752, Ben, new Vector3(1, 2, 3)),
                PlacedProps.PlaceOwned(VoidOfBen, 407, Ben, new Vector3(4, 5, 6)),
                PlacedProps.PlaceOwned(VoidOfAna, 407, Ana, new Vector3(7, 8, 9)),
            };
            try
            {
                Vaults.Open(ana.Player, Rustic);
                Vaults.Open(ana.Player, VoidOfBen);                                                                     // refused
                Vaults.Open(ana.Player, VoidOfAna);
                Vaults.Open(ana.Player, 0x7E13_FFFF);                                                                   // no such prop
                Golden.MatchPackets("Packets/Command/L13-Items-Vault", FakeWorld.Drain(ana),
                    "InteractionVault 0x50: a Rustic Stone Vault, someone else's Void Vault (refused), one's own, no prop (CommandGoldenTests).");
            }
            finally
            {
                Vaults.Forget(ana.Player);
                PlacedProps.Remove(placed);
            }
        }

        [Fact]
        public void Items_ClientLua_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession ana = world.Session(Ana, "Ana");
            ClientLua.Run(ana.Player, "HudStateManager:OnOpenBarberShop");
            ClientLua.Run(ana.Player, "Table:Method", 1.5f, -2f, 1e9f);
            ClientLua.Run(ana.Player, "");
            Golden.MatchPackets("Packets/Command/L13-Items-ClientLua", FakeWorld.Drain(ana),
                "InteractionRunClientLua 0x53: a method, three numbers, an empty name (CommandGoldenTests).");
        }

        // ------------------------------------------------------------------------------------------------ session / commands

        [Fact]
        public void Session_Positions_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession ana = world.Session(Ana, "Ana");
            FakeWorld.FeedUnchecked(ana, CommandWire(0x24, Body(w => { w.Write(0x7E13_00AAUL); w.Write((byte)1); w.Write((byte)1); })));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x24, Body(w => { w.Write(0x7E13_00ABUL); w.Write((byte)0); w.Write((byte)2); w.Write(9u); })));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x24, Body(w => { w.Write(0x7E13_00ACUL); w.Write((byte)0); })));   // short: second = 1
            FakeWorld.FeedUnchecked(ana, CommandWire(0x24, Body(w => w.Write((ushort)7))));                        // short: the defaults
            Golden.MatchPackets("Packets/Command/L13-Session-Positions", FakeWorld.Drain(ana),
                "RequestPlayerPositions 0x24 answered with RequestPlayerPositionsReply 0x25: a full body, trailing bytes, two short bodies (CommandGoldenTests).");
        }

        [Fact]
        public void Session_Afk_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession ana = world.Session(Ana, "Ana"), ben = world.Session(Ben, "Ben");
            ana.CharacterForTests.ZoneId = 5;
            ben.CharacterForTests.ZoneId = 5;
            foreach (WorldSession s in new[] { ana, ben })
                PlayerManager.PlayersForTests.Add(s.Player);
            FakeWorld.FeedUnchecked(ana, CommandWire(0x3B, Array.Empty<byte>()));                                 // away
            FakeWorld.FeedUnchecked(ana, CommandWire(0x3B, new byte[] { 1, 2, 3 }));                             // back
            FakeWorld.FeedUnchecked(ana, CommandWire(0x34, new byte[] { 1, 0, 0, 0 }));                          // HexPermissions: nothing
            FakeWorld.FeedUnchecked(ana, CommandWire(0x3F, new byte[] { 5 }));                                   // RendererDump: nothing
            foreach ((WorldSession s, string who) in new[] { (ana, "Ana"), (ben, "Ben") })
                Golden.MatchPackets($"Packets/Command/L13-Session-Afk-{who}", FakeWorld.Drain(s),
                    $"AFK 0x3B twice (away, back), then HexPermissions 0x34 and ReportRendererDump 0x3F, as {who} sees it (CommandGoldenTests).");
        }

        [Fact]
        public void Session_Commands_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession ana = world.Session(Ana, "Ana");
            PlayerManager.PlayersForTests.Add(ana.Player);
            Emotes.SendCommandList(ana.Player);                                                                        // 0x44, then 0x45 / 0x46
            FakeWorld.FeedUnchecked(ana, CommandWire(0x43, Body(w => { w.Write("emotelist"); w.Write(0u); })));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x43, Body(w => { w.Write("emoteclip"); w.Write(1u); w.Write("99"); w.Write(5u); })));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x43, Body(w =>
            {
                w.Write("nosuchcommand");
                w.Write(17u);
                for (int i = 0; i < 16; i++)
                    w.Write("a" + i);                                                                            // the 17th is never read
            })));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x43, Body(w => w.Write("emotelist"))));                   // no count: unreadable
            FakeWorld.FeedUnchecked(ana, CommandWire(0x47, Body(w => { w.Write(DynamicCommands.Hash("who")); w.Write("  "); })));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x47, Body(w => { w.Write(DynamicCommands.Hash("who")); w.Write(" an "); w.Write(3u); })));
            FakeWorld.FeedUnchecked(ana, CommandWire(0x47, Body(w => { w.Write(0x0BAD_F00Du); w.Write("x"); })));   // unknown hash
            FakeWorld.FeedUnchecked(ana, CommandWire(0x47, Body(w => w.Write(DynamicCommands.Hash("who")))));   // no line: unreadable
            Golden.MatchPackets("Packets/Command/L13-Session-Commands", FakeWorld.Drain(ana),
                "CommandList 0x44 with AddWorldCommand / AddZoneCommand 0x45 / 0x46, StringCommand 0x43 and ExecuteCommand 0x47 "
                + "(the /who world command) fed through the receive path (CommandGoldenTests).");
        }

        [Fact]
        public void Session_Teleport_MatchesTheGolden()
        {
            foreach (bool admin in new[] { false, true })
            {
                using var world = admin
                    ? new FakeWorld(c => c.Admins = new List<string> { "character:Ana" }, deterministic: true)
                    : new FakeWorld(deterministic: true);
                WorldSession ana = world.Session(Ana, "Ana");
                byte[] Vec4(float x, float y, float z) => Body(w => { w.Write(x); w.Write(y); w.Write(z); w.Write(1f); });
                FakeWorld.FeedUnchecked(ana, CommandWire(0x51, Vec4(2, 0, 2)));                                     // near (evac)
                FakeWorld.FeedUnchecked(ana, CommandWire(0x51, Vec4(900, 10, 900)));                                // far / cooldown
                FakeWorld.FeedUnchecked(ana, CommandWire(0x51, new byte[] { 1, 2, 3 }));                            // too short
                FakeWorld.FeedUnchecked(ana, CommandWire(0x52, Vec4(5, 6, 7).Concat(Body(w =>
                    { w.Write(0f); w.Write(0.7071f); w.Write(0f); w.Write(0.7071f); w.Write(0u); w.Write(0u); w.Write(0u); w.Write(0u); })).ToArray()));
                FakeWorld.FeedUnchecked(ana, CommandWire(0x52, Vec4(5, 6, 7).Concat(new byte[] { 1, 2 }).ToArray()));  // no rotation
                FakeWorld.FeedUnchecked(ana, CommandWire(0x3F6, Vec4(8, 9, 10).Concat(Body(w => w.Write(0x7E13_0F0FUL))).ToArray()));
                FakeWorld.FeedUnchecked(ana, CommandWire(0x3F6, Vec4(8, 9, 10).Concat(new byte[] { 4 }).ToArray()));  // no mover
                FakeWorld.FeedUnchecked(ana, CommandWire(0x52, Body(w => { w.Write(float.NaN); w.Write(0f); w.Write(0f); w.Write(0f); })));
                string who = admin ? "Admin" : "Player";
                Golden.MatchPackets($"Packets/Command/L13-Session-Teleport-{who}", FakeWorld.Drain(ana),
                    $"TeleportToLocation 0x51, TeleportToLocationEx 0x52 and TeleportManagedToLocation 0x3F6 from {(admin ? "an admin" : "a player")}: "
                    + "near, far, short, with and without the rotation or the mover, not a number (CommandGoldenTests).");
            }
        }

        // ------------------------------------------------------------------------------------------------ admin

        /// <summary>
        /// The admin subs (AdminCommands, AdminCommands.Items, AdminCommands.Monitor) with well-formed bodies, short ones
        /// and bodies that end inside a later field, from an admin and from a player (refused by the gate), as the sender
        /// and a player in the same zone see it.
        /// </summary>
        [Fact]
        public void Admin_Commands_MatchesTheGolden()
        {
            foreach (bool admin in new[] { true, false })
            {
                using var world = admin
                    ? new FakeWorld(c => c.Admins = new List<string> { "character:Ana" }, deterministic: true)
                    : new FakeWorld(deterministic: true);
                using IDisposable database = PlayerGoldenDatabase.Use();
                world.Define(new ItemDefinitionManager.ItemDefinition { Id = 7001, MaxStack = 99 });
                WorldSession ana = world.Session(Ana, "Ana", FakeWorld.Item(7001, 3), FakeWorld.Item(7001, 2, slot: 1));
                WorldSession ben = world.Session(Ben, "Ben", FakeWorld.Item(7001, 1));
                ana.CharacterForTests.ZoneId = 5;
                ben.CharacterForTests.ZoneId = 5;
                foreach (WorldSession s in new[] { ana, ben })
                    PlayerManager.PlayersForTests.Add(s.Player);
                void Send(ushort sub, byte[] body) => FakeWorld.FeedUnchecked(ana, CommandWire(sub, body));
                byte[] Identity(string name) => Body(w => { w.Write(0u); w.Write(0u); w.Write(0u); w.Write(name); w.Write(""); });

                Send(0x42E, Body(w => { w.Write(0UL); w.Write("Ben"); w.Write(0UL); }));                       // /goto Ben
                Send(0x42E, Body(w => { w.Write(0UL); w.Write("Nobody"); }));                                   // nobody online
                Send(0x42E, Body(w => w.Write(0UL)));                                                           // the name missing
                Send(0x430, Body(w => { w.Write(Ana); w.Write(""); }));                                         // /goto waypoint
                Send(0x4B5, Body(w => { w.Write(0UL); w.Write("Ben"); }));                                      // /target Ben
                Send(0x4B5, Body(w => { w.Write(Ben); w.Write(""); }));                                         // by guid
                Send(0x458, new byte[] { 1 });                                                                  // /hideme on
                Send(0x458, Array.Empty<byte>());                                                               // off (no byte)
                Send(0x4D8, Body(w => w.Write(12.5f)));                                                         // /runspeed
                Send(0x4D8, Body(w => w.Write(0f)));                                                            // reset
                Send(0x4D8, Body(w => w.Write(float.NaN)));
                Send(0x429, new byte[] { 0, 0, 12, 30, 0xFF, 0, 0, 0, 0 });                                     // /gametime 12:30
                Send(0x429, new byte[] { 0, 0, 0xFF, 0xFF, 0xFF }.Concat(BitConverter.GetBytes(2f)).ToArray()); // warp 2
                Send(0x429, new byte[] { 0, 0, 12 });                                                           // short
                Send(0x42A, Body(w => { w.Write(1u); w.Write(10u); w.Write(20u); w.Write(30u); }));            // /clienttime set
                Send(0x42A, Body(w => { w.Write(4u); w.Write(0u); w.Write(0u); w.Write(0u); w.Write((byte)9); })); // sync, trailing
                Send(0x42A, Body(w => { w.Write(9u); w.Write(0u); w.Write(0u); w.Write(0u); }));               // unknown mode
                Send(0x42A, Body(w => { w.Write(1u); w.Write(10u); }));                                         // short
                byte[] Prop(uint id) => Body(w =>
                {
                    w.Write(id);
                    foreach (float f in new[] { 1f, 2f, 3f, 0f, 0f, 0f, 1f, 1f, 1f, 1f, 1f })
                        w.Write(f);
                });
                Send(0x4EA, Body(w => w.Write(0u)));                                                            // /prop: none
                Send(0x4EA, Body(w => w.Write(1u)).Concat(Prop(123456)).ToArray());                             // one, no model
                Send(0x4EA, Body(w => w.Write(2u)).Concat(Prop(1)).Concat(new byte[] { 1, 2, 3 }).ToArray());   // the second ends early
                Send(0x4EA, Body(w => w.Write(65u)));                                                           // too many
                Send(0x4ED, Array.Empty<byte>());                                                               // delete all props
                byte[] vehicle = Body(w => { w.Write(3u); w.Write((byte)1); w.Write(1f); w.Write(2f); w.Write(3f); w.Write(0.5f); w.Write(0f); });
                Send(0x49C, vehicle);
                Send(0x49C, vehicle.Concat(new byte[] { 1 }).ToArray());                                        // auto-mount
                Send(0x49C, vehicle[..10]);                                                                     // short
                Send(0x4F0, Body(w => { w.Write(0UL); w.Write(77u); }));                                        // /setmodel self
                Send(0x4F0, Body(w => { w.Write(Ben); w.Write(0u); }));                                         // Ben (own body)
                Send(0x4F0, Body(w => { w.Write(0x7E13_0FFFUL); w.Write(5u); }));                               // nobody
                Send(0x499, Body(w => { w.Write("Ben"); w.Write(0UL); w.Write(5u); w.Write(1u); w.Write(2u); })); // /ammo
                Send(0x4EE, Body(w => { w.Write(0UL); w.Write("add"); w.Write("1 2"); }));                      // /weaponset
                Send(0x4EF, Body(w => { w.Write(Ben); w.Write("spawn"); w.Write(""); }));                       // /placedeffect
                Send(0x4EF, Body(w => { w.Write(Ben); w.Write("spawn"); }));                                    // short
                Send(0x4F1, new byte[] { 1 });                                                                  // free-fly hide
                Send(0x4CF, Identity("Ben").Concat(Identity("")).ToArray());                                    // /friend forceadd Ben
                Send(0x4CF, Identity("Ben"));                                                                   // no source
                Send(0x4D0, Identity("Ben").Concat(Identity("Ana")).ToArray());                                 // /friend remove Ben
                Send(0x4D0, Identity("Ben")[..9]);                                                              // short
                Send(0x3EC, Body(w => { w.WriteUShort(1); w.Write(5u); w.Write(0UL); }));                       // /profile add
                Send(0x3EC, Body(w => { w.WriteUShort(3); w.Write(5u); w.Write(10u); w.Write(Ben); }));         // setxp
                Send(0x3EC, Body(w => { w.WriteUShort(7); w.Write(0UL); }));                                    // list
                Send(0x3EC, Body(w => { w.WriteUShort(12); w.Write(1u); }));                                    // unknown profile sub
                Send(0x3EC, Body(w => { w.WriteUShort(4); w.Write(5u); }));                                     // short
                // Items
                Send(0x3EA, Body(w => { w.Write(7001u); w.Write(0u); w.Write(2u); w.Write(0UL); }));            // /item add
                Send(0x3EA, Body(w => { w.Write(7001u); w.Write(4u); w.Write(0u); w.Write(Ben); }));            // to Ben, tint
                Send(0x3EA, Body(w => { w.Write(9999u); w.Write(0u); w.Write(1u); w.Write(0UL); }));            // no such item
                Send(0x3EB, Body(w => { w.Write(0x5000_0002UL); w.Write(0UL); w.Write((byte)0); }));            // /item delete
                Send(0x3EB, Body(w => { w.Write(0x5000_0002UL); w.Write(0UL); w.Write((byte)1); }));            // undelete
                Send(0x433, Body(w => { w.Write(7001u); w.Write(1u); w.Write(Ben); }));                         // delete by id
                Send(0x434, Body(w => w.Write(0UL)));                                                           // /item list
                Send(0x48A, Body(w => { w.Write(0UL); w.Write(7001u); }));                                      // /item check
                Send(0x4F3, Body(w => { w.Write(7001u); w.Write(-1); w.Write(1u); }));                          // /item random
                foreach (ushort sub in new ushort[] { 0x4F2, 0x4F4, 0x4FF, 0x4FA, 0x500 })                      // vault, collect ...
                    Send(sub, Body(w => { w.Write(7001UL); w.Write(0UL); w.Write((byte)1); }));
                Send(0x4F2, Body(w => { w.Write(0UL); w.Write(0UL); w.Write((byte)0); }));                      // unvault all
                Send(0x4DA, Body(w => { w.Write(0u); w.Write(1u); w.Write(10u); }));                            // grief points
                Send(0x4DA, Body(w => { w.Write(0u); w.Write(2u); w.Write(3u); }));                             // grief level
                Send(0x4DA, Body(w => { w.Write(0u); w.Write(3u); }));                                          // grief reset
                Send(0x4DA, Body(w => { w.Write(0u); w.Write(9u); }));                                          // unknown type
                Send(0x4DA, Body(w => { w.Write(0u); w.Write(1u); }));                                          // short
                Send(0x434, new byte[] { 1, 2, 3 });                                                            // short
                // Monitor
                Send(0x4A9, Array.Empty<byte>());
                Send(0x4CC, Body(w => w.Write(0u)));
                Send(0x4FC, Body(w => { w.Write(Ben); w.Write((byte)1); }));
                Send(0x4FC, Body(w => w.Write(Ben)));
                Send(0x4A7, new byte[] { 1, 2, 3 });                                                            // path query: short
                Send(0x4A7, Body(w => { for (int i = 0; i < 8; i++) w.Write(float.NaN); w.Write((byte)0); }));   // not numbers
                string who = admin ? "Admin" : "Player";
                foreach ((WorldSession s, string name) in new[] { (ana, "Ana"), (ben, "Ben") })
                    Golden.MatchPackets($"Packets/Command/L13-Admin-{who}-{name}", FakeWorld.Drain(s),
                        $"The admin subs from {(admin ? "an admin" : "a player (refused)")}: goto, target, hideme, runspeed, gametime, "
                        + $"clienttime, prop, vehicle, setmodel, ammo, weaponset, placedeffect, friend, profile, item, grief, monitor, as {name} "
                        + "sees it (CommandGoldenTests).");
            }
        }

        // ------------------------------------------------------------------------------------------------ helpers

        /// <summary>A body as the client writes it.</summary>
        private static byte[] Body(Action<GamePacketWriter> write) => Wire.Write(write);

        /// <summary>A name block {3 × u32, string first, string last}, then a u64 guid.</summary>
        private static byte[] NameBlockBody(string first, string last, ulong guid) => Body(w =>
        {
            w.Write(0u); w.Write(0u); w.Write(0u);
            w.Write(first);
            w.Write(last);
            w.Write(guid);
        });

        /// <summary>Command 0x1E with this sub and body, as the client sends it.</summary>
        private static byte[] CommandWire(ushort sub, byte[] body)
            => ZoneWire.Of(ZoneMessageOpcode.CommandBase, BitConverter.GetBytes(sub).Concat(body).ToArray());
    }
}

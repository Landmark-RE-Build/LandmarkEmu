using static LandmarkEmulator.Tests.Support.PlayerGoldenWorld;

namespace LandmarkEmulator.Tests.Rules
{
    /// <summary>
    /// Goldens of the per-player packet builders and state changes of <see cref="WorldSession"/> (docs/refactor-plan.md,
    /// the player rework, step P0b): recorded on the unchanged code, they must stay byte-identical while those members move
    /// to the player class. Each test says which scenario it records; all run in a <see cref="PlayerGoldenWorld"/> (manual
    /// clock, seeded random numbers, empty database, fixture tables and characters) and run twice, the two runs compared,
    /// before matching (<see cref="PlayerGoldenAssert"/>).
    ///
    /// <para>Files: <c>Golden/Player/&lt;Builder&gt;/&lt;case&gt;.hex</c> hold whole wire packets (as the client receives
    /// them: the message is queued on a carrier session and flushed, <see cref="PlayerGoldenWorld.WireOf"/>);
    /// <c>.txt</c> files hold sequences (one line per step: what was called, what it returned, the packets it queued as
    /// opcode + hex, and the state the step changed). Re-record only for a deliberate change, in a tests-only commit:
    /// <c>GOLDEN_RECORD=1 TEST_FILTER=PlayerGoldenTests tools/refactor/buildq.sh test</c> (Golden/README.md).</para>
    /// </summary>
    public sealed class PlayerGoldenTests : IDisposable
    {
        public void Dispose() => FakeWorld.Reset();

        private const string Area = "Player";

        /// <summary>Runs a packet scenario twice (fresh worlds), checks both runs agree, then matches the golden.</summary>
        private static void Packets(string name, string description, Func<List<byte[]>> scenario)
        {
            List<byte[]> first = scenario(), second = scenario();
            PlayerGoldenAssert.SamePackets(name, first, second);
            Golden.MatchPackets($"{Area}/{name}", first, description);
        }

        /// <summary>Runs a text scenario twice (fresh worlds), checks both runs agree, then matches the golden.</summary>
        private static void Text(string name, string description, Func<string> scenario)
        {
            string first = scenario(), second = scenario();
            PlayerGoldenAssert.SameText(name, first, second);
            Golden.MatchText($"{Area}/{name}", first, description);
        }

        private static string Lines(IEnumerable<byte[]> packets)
        {
            var text = new StringBuilder();
            foreach (byte[] packet in packets)
                text.Append("  ").Append(PlayerGoldenAssert.Line(packet)).Append('\n');
            return text.ToString();
        }

        // ------------------------------------------------------------------------------------------------ AddLightweightPc

        /// <summary>
        /// BuildAddLightweightPc: how each fixture is shown to other clients right after its login (no movement yet: the
        /// saved spot, rotation or identity, model, profile, membership flag, name), and Bravo again after a movement
        /// update moved and turned it (the latest known position wins over the saved one).
        /// </summary>
        [Fact]
        public void AddLightweightPc_OfEachFixture()
        {
            foreach (Fixture f in Fixtures)
                Packets($"AddLightweightPc/{f.Name}", $"BuildAddLightweightPc of {f.Name} after its login (Rules/PlayerGoldenTests.cs).", () =>
                {
                    using var world = new PlayerGoldenWorld();
                    WorldSession subject = world.LoggedIn(f);
                    return world.WireOf(subject.Player.BuildAddLightweightPc());
                });
            Packets("AddLightweightPc/Bravo-AfterMovement", "BuildAddLightweightPc of Bravo after a full movement update elsewhere.", () =>
            {
                using var world = new PlayerGoldenWorld();
                WorldSession subject = world.LoggedIn(Bravo);
                FakeWorld.Feed(subject, PlayerGoldenFrames.Full(new Vector3(-40.25f, 31f, 77.5f),
                    Quaternion.CreateFromAxisAngle(Vector3.UnitY, -1.25f), new Vector3(0f, -3f, 0f), PlayerGoldenFrames.Jumping), Channel.PositionUpdate);
                FakeWorld.Drain(subject);
                return world.WireOf(subject.Player.BuildAddLightweightPc());
            });
        }

        // ------------------------------------------------------------------------------------------------ LightweightToFullPc

        /// <summary>
        /// BuildLightweightToFullPc: each fixture's full character (model, customisations, chat bubble, title, AFK,
        /// temporary look, guild tag, stats for others, character stats) before it moved (the empty movement body), and
        /// Bravo's after a full movement update while sitting (the newest full body, in the remote frame, goes in it).
        /// </summary>
        [Fact]
        public void LightweightToFullPc_OfEachFixture()
        {
            foreach (Fixture f in Fixtures)
                Packets($"LightweightToFullPc/{f.Name}", $"BuildLightweightToFullPc of {f.Name} after its login (Rules/PlayerGoldenTests.cs).", () =>
                {
                    using var world = new PlayerGoldenWorld();
                    WorldSession subject = world.LoggedIn(f);
                    return world.WireOf(subject.Player.BuildLightweightToFullPc());
                });
            Packets("LightweightToFullPc/Bravo-AfterFullMovement", "BuildLightweightToFullPc of Bravo after a sitting full movement update.", () =>
            {
                using var world = new PlayerGoldenWorld();
                WorldSession subject = world.LoggedIn(Bravo);
                FakeWorld.Feed(subject, PlayerGoldenFrames.Full(Bravo.Position + new Vector3(1f, 0f, 1f), Bravo.Rotation, Vector3.Zero,
                    PlayerGoldenFrames.Sitting), Channel.PositionUpdate);
                FakeWorld.Drain(subject);
                return world.WireOf(subject.Player.BuildLightweightToFullPc());
            });
        }

        // ------------------------------------------------------------------------------------------------ equipment

        /// <summary>
        /// EquipmentSlotPackets: the slot packets that draw each fixture's visible equipment (Alpha: none; Bravo: chest,
        /// feet, main hand and the shield as off hand right after it; Charlie: a staff with an ambient effect and a
        /// grappling hook).
        /// </summary>
        [Fact]
        public void EquipmentSlotPackets_OfEachFixture()
        {
            foreach (Fixture f in Fixtures)
                Packets($"EquipmentSlots/{f.Name}", $"EquipmentSlotPackets of {f.Name} (Rules/PlayerGoldenTests.cs).", () =>
                {
                    using var world = new PlayerGoldenWorld();
                    WorldSession subject = world.LoggedIn(f);
                    return world.WireOf(subject.Player.EquipmentSlotPackets().ToArray());
                });
        }

        /// <summary>
        /// OffHandChange between two snapshots of the visible equipment: nothing when the main hand stays, the shield set
        /// when the sword-and-shield comes into the hand, emptied when it is swapped for an item without a second model or
        /// put away, nothing for a plain item coming or going. One line per case: "none" or the packet.
        /// </summary>
        [Fact]
        public void OffHandChange_Cases()
        {
            Text("OffHandChange/Cases", "OffHandChange cases on Bravo (Rules/PlayerGoldenTests.cs): case name, then none or the packet.", () =>
            {
                using var world = new PlayerGoldenWorld();
                WorldSession bravo = world.LoggedIn(Bravo);
                Dictionary<uint, CharacterItemModel> worn = bravo.Player.VisibleEquipment();
                CharacterItemModel sword = worn[Inventory.MainHandSlot];
                CharacterItemModel staff = FakeWorld.Item(GlowingStaff, 1, Inventory.EquippedContainer, 2);
                var none = new Dictionary<uint, CharacterItemModel>();
                Dictionary<uint, CharacterItemModel> With(CharacterItemModel main) => new() { [Inventory.MainHandSlot] = main };
                var cases = new (string Name, Dictionary<uint, CharacterItemModel> Before, Dictionary<uint, CharacterItemModel> After)[]
                {
                    ("same main hand", worn, bravo.Player.VisibleEquipment()),
                    ("sword-and-shield taken in", none, With(sword)),
                    ("sword-and-shield swapped for the staff", With(sword), With(staff)),
                    ("staff swapped for the sword-and-shield", With(staff), With(sword)),
                    ("staff taken in", none, With(staff)),
                    ("staff put away", With(staff), none),
                    ("sword-and-shield put away", With(sword), none),
                };
                var text = new StringBuilder();
                foreach ((string name, var before, var after) in cases)
                {
                    IWritable change = bravo.Player.OffHandChange(before, after);
                    text.Append(name).Append(": ");
                    text.Append(change == null ? "none\n" : PlayerGoldenAssert.Line(world.WireOf(change).Single()) + "\n");
                }
                return text.ToString();
            });
        }

        /// <summary>
        /// Three players in the world: Alpha and Bravo on landscape 406, Charlie moved to 407. Who gets Bravo's equipment
        /// changes (EquipmentAudience: the player and the players on its landscape), and the packets of two changes
        /// (SendEquipmentChanges): the main hand swapped from the sword-and-shield to a staff (slot set, off hand
        /// emptied, calculated stats), and the boots used up by TakeItem (item delete, slot unset).
        /// </summary>
        [Fact]
        public void SendEquipmentChanges_Audience()
        {
            Text("SendEquipmentChanges/Audience", "Bravo's equipment changes with Alpha (same landscape) and Charlie (another) in the world.", () =>
            {
                using var world = new PlayerGoldenWorld();
                WorldSession alpha = world.InWorld(Alpha);
                WorldSession bravo = world.InWorld(Bravo, alpha);
                WorldSession charlie = world.InWorld(Charlie, alpha, bravo);
                charlie.CharacterForTests.ZoneId = 407;
                var everyone = new[] { alpha.Player, bravo.Player, charlie.Player };
                var text = new StringBuilder();
                text.Append("audience of Bravo from [Alpha, Charlie]: ")
                    .Append(string.Join(", ", bravo.Player.EquipmentAudience(new[] { alpha.Player, charlie.Player }).Select(s => s.CharacterName))).Append('\n');
                text.Append("audience of Bravo from [Alpha, Bravo, Charlie]: ")
                    .Append(string.Join(", ", bravo.Player.EquipmentAudience(everyone).Select(s => s.CharacterName))).Append('\n');
                text.Append("audience of Charlie from [Alpha, Bravo, Charlie]: ")
                    .Append(string.Join(", ", charlie.Player.EquipmentAudience(everyone).Select(s => s.CharacterName))).Append('\n');

                void Record(string what)
                {
                    text.Append(what).Append('\n');
                    foreach (Player s in everyone)
                        text.Append(s.CharacterName).Append(":\n").Append(Lines(FakeWorld.Drain(s.Session)));
                }

                // The staff into the bag first (its item packets are part of the record), then the swap.
                bravo.Player.GiveItem(GlowingStaff, 1);
                Record("Bravo is given a staff (GiveItem)");
                Dictionary<uint, CharacterItemModel> before = bravo.Player.VisibleEquipment();
                CharacterItemModel sword = before[Inventory.MainHandSlot];
                CharacterItemModel staff = bravo.Player.Inventory.Items.Single(i => i.ItemDefinitionId == GlowingStaff);
                (sword.Container, sword.Slot) = (Inventory.BagContainer, 9);
                (staff.Container, staff.Slot) = (Inventory.EquippedContainer, 2);
                bravo.Player.SendEquipmentChanges(before);
                Record("Bravo swaps the sword-and-shield for the staff (SendEquipmentChanges)");
                Assert.True(bravo.Player.TakeItem(Boots, 1));
                Record("Bravo's worn boots are used up (TakeItem)");
                return text.ToString();
            });
        }

        // ------------------------------------------------------------------------------------------------ items and coins

        /// <summary>
        /// Item and coin changes on Bravo (120 stone in a stack of up to 1000, 250 Lumens), in order, with each call's
        /// result, the packets it queued and the stacks afterwards: GiveItem onto an existing stack and as a new item,
        /// TakeItem in part and beyond what is held (refused), TakeFromStack emptying a stack, an unknown stack,
        /// ChangeCoins up, down and beyond the purse (refused), SendCurrencies.
        /// </summary>
        [Fact]
        public void Items_GiveTakeCoins()
        {
            Text("Items/Sequence", "Item and coin changes on Bravo (Rules/PlayerGoldenTests.cs): call, result, packets, stacks after.", () =>
            {
                using var world = new PlayerGoldenWorld();
                WorldSession bravo = world.LoggedIn(Bravo);
                var text = new StringBuilder();
                void Step(string call, Func<object> action)
                {
                    object result = action();
                    text.Append(call).Append(" -> ").Append(result switch
                    {
                        null => "null",
                        CharacterItemModel item => $"stack {item.Id:X} of {item.ItemDefinitionId}",
                        _ => result.ToString(),
                    }).Append('\n');
                    text.Append(Lines(FakeWorld.Drain(bravo)));
                    text.Append("  stacks: ").Append(string.Join(" ", bravo.Player.Inventory.Items.OrderBy(i => i.Id)
                        .Select(i => $"{i.Id:X}:{i.ItemDefinitionId}x{i.Count}@{i.Container}/{i.Slot}"))).Append('\n');
                    text.Append("  coins: ").Append(bravo.Player.Coins).Append('\n');
                }
                ulong stone = bravo.Player.Inventory.Items.Single(i => i.ItemDefinitionId == Stone).Id;
                Step("GiveItem(stone, 30)", () => { bravo.Player.GiveItem(Stone, 30); return "done"; });
                Step("GiveItem(boots, 1)", () => { bravo.Player.GiveItem(Boots, 1); return "done"; });
                Step("TakeItem(stone, 50)", () => bravo.Player.TakeItem(Stone, 50));
                Step("TakeItem(stone, 1000)", () => bravo.Player.TakeItem(Stone, 1000));
                Step("TakeFromStack(stone stack, 100)", () => bravo.Player.TakeFromStack(stone, 100));
                Step("TakeFromStack(unknown, 1)", () => bravo.Player.TakeFromStack(0xDEAD_BEEF, 1));
                Step("ChangeCoins(+25)", () => bravo.Player.ChangeCoins(25));
                Step("ChangeCoins(-75)", () => bravo.Player.ChangeCoins(-75));
                Step("ChangeCoins(-10000)", () => bravo.Player.ChangeCoins(-10_000));
                Step("SendCurrencies()", () => { bravo.Player.SendCurrencies(); return "done"; });
                return text.ToString();
            });
        }

        // ------------------------------------------------------------------------------------------------ action bars

        /// <summary>
        /// The action bars of Bravo after its login (SendSelf's hotbars: the fixture defaults, nothing saved) and through
        /// a sequence of changes: SetActionSlot with an owned item, a definition, an invalid bar and an item not owned
        /// (both refused), PlaceOnActionBar for an item already on a bar and for a stack (the first free slot),
        /// ForgetActionSlots for one slot and for all. Each step: the call, its result, the reply packets, the server's
        /// copy of every slot that is not empty.
        /// </summary>
        [Fact]
        public void ActionBar_Sequence()
        {
            Text("ActionBar/Sequence", "Bravo's action bar changes (Rules/PlayerGoldenTests.cs): call, result, replies, the server's copy.", () =>
            {
                using var world = new PlayerGoldenWorld();
                WorldSession bravo = world.LoggedIn(Bravo);
                CharacterItemModel pick = bravo.Player.Inventory.Items.Single(i => i.ItemDefinitionId == Pick);
                CharacterItemModel stone = bravo.Player.Inventory.Items.Single(i => i.ItemDefinitionId == Stone);
                var text = new StringBuilder();
                void Copy()
                {
                    var slots = new List<string>();
                    for (uint bar = 0; bar < 2; bar++)
                        for (uint slot = 0; slot < 10; slot++)
                            if (bravo.Player.ActionSlot(bar, slot) is var (type, value) && (type != 0 || value != 0))
                                slots.Add($"{bar}/{slot}={type}:{value:X}");
                    text.Append("  copy: ").Append(slots.Count == 0 ? "(all empty)" : string.Join(" ", slots)).Append('\n');
                }
                void Step(string call, Func<object> action)
                {
                    object result = action();
                    text.Append(call).Append(" -> ").Append(result).Append('\n').Append(Lines(FakeWorld.Drain(bravo)));
                    Copy();
                }
                text.Append("after login\n");
                Copy();
                Step("SetActionSlot(0, 1, item, pick)", () => { bravo.Player.SetActionSlot(0, 1, Player.ActionSlotItem, pick.Id); return "done"; });
                Step("SetActionSlot(0, 2, definition, stone)", () => { bravo.Player.SetActionSlot(0, 2, Player.ActionSlotItemDefinition, Stone); return "done"; });
                Step("SetActionSlot(5, 0, empty) (no such bar)", () => { bravo.Player.SetActionSlot(5, 0, Player.ActionSlotEmpty, 0); return "done"; });
                Step("SetActionSlot(0, 4, item, not owned)", () => { bravo.Player.SetActionSlot(0, 4, Player.ActionSlotItem, 0xDEAD); return "done"; });
                Step("PlaceOnActionBar(pick)", () => bravo.Player.PlaceOnActionBar(pick));
                Step("PlaceOnActionBar(stone)", () => bravo.Player.PlaceOnActionBar(stone));
                Step("ForgetActionSlots(0, 1)", () => { bravo.Player.ForgetActionSlots(0, 1); return "done"; });
                Step("ForgetActionSlots()", () => { bravo.Player.ForgetActionSlots(); return "done"; });
                return text.ToString();
            });
        }

        // ------------------------------------------------------------------------------------------------ the guard

        /// <summary>
        /// Every player golden (this class, PlayerLoginGoldenTests, PlayerMovementGoldenTests, PlayerSessionEndGoldenTests) run once more, between two
        /// fingerprints of the game's static state (<see cref="StaticFingerprint"/>, both taken after a reset): a lazily
        /// built cache the goldens fill (from the fixture tables, the empty game-data folder or the empty database) and
        /// <see cref="PlayerGoldenWorld"/> does not empty and restore would change what later tests see, and its contents
        /// could depend on what ran before a golden. Such a field belongs in <see cref="PlayerGoldenWorld.Caches"/>.
        /// </summary>
        [Fact]
        public void PlayerGoldenWorld_LeavesNoCacheBehind()
        {
            // FakeWorld's own one-time set-up (its static constructor, the equipped-slot table) is not the goldens' doing.
            new FakeWorld().Dispose();
            FakeWorld.Reset();
            Dictionary<string, string> before = StaticFingerprint.Take();
            foreach (Type type in new[] { typeof(PlayerGoldenTests), typeof(PlayerLoginGoldenTests), typeof(PlayerMovementGoldenTests),
                typeof(PlayerSessionEndGoldenTests) })
                foreach (MethodInfo test in type.GetMethods().Where(m => m.GetCustomAttribute<FactAttribute>() != null
                    && m.Name != nameof(PlayerGoldenWorld_LeavesNoCacheBehind)))
                {
                    object instance = Activator.CreateInstance(type)!;
                    try
                    {
                        test.Invoke(instance, null);
                    }
                    catch (TargetInvocationException e) when (e.InnerException != null)
                    {
                        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
                    }
                    finally
                    {
                        ((IDisposable)instance).Dispose();
                    }
                }
            FakeWorld.Reset();
            List<string> changed = StaticFingerprint.Changed(before, StaticFingerprint.Take());
            Assert.True(changed.Count == 0, "static state the player goldens left changed (add the field to PlayerGoldenWorld.Caches):\n  "
                + string.Join("\n  ", changed));
        }

        // ------------------------------------------------------------------------------------------------ stream holds

        /// <summary>
        /// StreamsOnHold over manual-clock time (Bravo in the world): a teleport's arrival (SetPosition) holds for 60 s,
        /// or 5 s after ArrivalConfirmed; a re-zone in flight (RezoneTarget) holds until Teleport.PendingRezoneLimit; the
        /// loading-screen hold until its end or its release. One line per moment: time since the start and the flags.
        /// </summary>
        [Fact]
        public void StreamsOnHold_Timing()
        {
            Text("StreamsOnHold/Timing", "Bravo's stream hold flags over time (Rules/PlayerGoldenTests.cs).", () =>
            {
                using var world = new PlayerGoldenWorld();
                WorldSession bravo = world.InWorld(Bravo);
                DateTime start = GameClock.UtcNow;
                var text = new StringBuilder();
                void Note(string what) => text.Append($"{(GameClock.UtcNow - start).TotalMilliseconds,8:0} ms {what}: arriving={bravo.Player.IsArriving} "
                    + $"rezone={bravo.Player.RezoneTarget != null} loading={bravo.Player.LoadingHoldsStreams} onHold={bravo.Player.StreamsOnHold}\n");
                void Wait(int ms, string what)
                {
                    world.World.Advance(ms);
                    Note(what);
                }
                Note("in the world");
                bravo.Player.SetPosition(new Vector3(500f, 30f, 500f));
                Note("teleported (SetPosition)");
                Wait(30_000, "+30 s");
                bravo.Player.ArrivalConfirmed();
                Note("ArrivalConfirmed");
                Wait(4_999, "+4.999 s");
                Wait(2, "+0.002 s");
                bravo.Player.SetPosition(new Vector3(-500f, 30f, 500f));
                Note("teleported again");
                Wait(59_999, "+59.999 s");
                Wait(2, "+0.002 s");
                bravo.Player.RezoneTarget = new Vector3(1f, 2f, 3f);
                bravo.Player.RezoneStarted = GameClock.UtcNow;
                Note("re-zone started");
                Wait((int)Teleport.PendingRezoneLimit.TotalMilliseconds - 1, "just before the pending re-zone limit");
                Wait(2, "just after it");
                bravo.Player.RezoneTarget = null;
                Note("re-zone done");
                bravo.Player.HoldStreamsUntil(GameClock.UtcNow.AddSeconds(10));
                Note("loading-screen hold for 10 s");
                Wait(9_999, "+9.999 s");
                Wait(2, "+0.002 s");
                bravo.Player.HoldStreamsUntil(GameClock.UtcNow.AddSeconds(10));
                Note("loading-screen hold again");
                bravo.Player.ReleaseStreamHold();
                Note("released");
                return text.ToString();
            });
        }
    }
}

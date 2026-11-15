// InventoryGoldenTests.cs: the request and send-site goldens of the Inventory family (InventoryBase 0x2D, u16 sub), recorded
// on the code before the family got its models (rewrite Phase 4 lane L5, commit A of the per-family recipe,
// docs/packets/recipe.md). The ItemTooltipReply bodies are pinned already (Golden/Packets/Inventory/ItemTooltip-*.hex,
// ModelMappingGoldenTests).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// The Inventory family's packets as whole wire packets (<c>Golden/Packets/Inventory/</c>):
    /// <list type="bullet">
    ///   <item><c>Request-&lt;case&gt;.hex</c>: what the player is sent for each request fed through the receive path, with
    ///     a bag of three stacks: TransferItem (0x16: a bag move, an unknown item, a chest owner without a chest, an
    ///     over-long and a short body; each answered by TransferItemResponse 0x19), the three tooltip requests (0x0F,
    ///     0x10, 0x11) for an unknown item / definition, a definition tooltip (0x11) and an instance tooltip (0x0F) answered
    ///     with ItemTooltipReply 0x12 (a definition with a record), DeleteItem (0x0B: part of a stack, an unknown item, short),
    ///     ToggleAutoResupply (0x0D), RearrangeItemSlots (0x0E: the bag sorted, short), EquipByGuid (0x03), EquippedRemove
    ///     (0x02), ActivateItem (0x15: an item without a use, an unknown item), EquipByItemRecord (0x08), OverflowAbsorb
    ///     (0x1C, nothing in overflow) and an unknown sub (0x06).</item>
    ///   <item><c>Send-&lt;case&gt;.hex</c>: ShowActivationFailure 0x1E (Game/Items/ItemUses.Refuse) and the storage
    ///     growth of a storage expander: SetSize 0x17 (the bag) and SetVoxelStorage 0x1D (Game/Items/ItemUses.Expand).</item>
    ///   <item><c>Send-GrapplingHookEquipped.hex</c>: GrapplingHookEquipped 0x18 {bool} as the first ClientIsReady sends
    ///     it (Game/Sessions/ZoneIn.cs, lane L12's site; rewrite Phase 5 wave D1).</item>
    /// </list>
    /// </summary>
    public sealed class InventoryGoldenTests
    {
        private const uint Stone = 0x7A2D_01, Potion = 0x7A2D_02, Expander = 0x7A2D_03, Tooltipped = 0x7A2D_04;
        private const ulong Me = 0x7A2D_0001;

        private static (WorldSession Player, CharacterItemModel Stone, CharacterItemModel Potion, CharacterItemModel Expander) Player(FakeWorld world)
        {
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Stone, MaxStack = 100 });
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Potion, MaxStack = 20 });
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Expander, MaxStack = 5 });
            // A definition with a record, so a tooltip request is answered (ItemTooltipReply 0x12, the whole wire packet).
            world.Define(new ItemDefinitionManager.ItemDefinition
                { Id = Tooltipped, NameId = 11, DescriptionId = 12, ImageSetId = 13, MaxStack = 1, RawData = new byte[] { 0xAA, 0xBB } });
            CharacterItemModel stone = FakeWorld.Item(Stone, 40, slot: 2), potion = FakeWorld.Item(Potion, 5, slot: 0),
                expander = FakeWorld.Item(Expander, 2, slot: 5);
            WorldSession player = world.Session(Me, "Packer", stone, potion, expander);
            FakeWorld.Drain(player);
            return (player, stone, potion, expander);
        }

        public static IEnumerable<object[]> Requests => new[]
        {
            "TransferMove", "TransferUnknown", "TransferChest", "TransferTrailing", "TransferShort",
            "TooltipInstance", "TooltipFull", "TooltipDefinition", "TooltipShort", "TooltipKnownDefinition", "TooltipKnownInstance",
            "Delete", "DeleteUnknown", "DeleteShort", "ToggleAutoResupply", "ToggleShort", "Rearrange", "RearrangeShort",
            "EquipByGuid", "EquipByGuidShort", "EquippedRemove", "EquippedRemoveShort", "Activate", "ActivateUnknown",
            "ActivateShort", "EquipByItemRecord", "OverflowAbsorb", "UnknownSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            (WorldSession player, CharacterItemModel stone, CharacterItemModel potion, _) = Player(world);
            ulong known = 0;
            if (name == "TooltipKnownInstance")
            {
                player.Player.GiveItem(Tooltipped, 1);
                known = player.Player.Inventory.Items.First(i => i.ItemDefinitionId == Tooltipped).Id;
                FakeWorld.Drain(player);
            }
            (ushort sub, byte[] body) = name switch
            {
                "TransferMove" => ((ushort)0x16, Transfer(1, Inventory.BagContainer, 9, 1, Inventory.BagContainer, 2, stone.Id, 40, false)),
                "TransferUnknown" => ((ushort)0x16, Transfer(1, Inventory.BagContainer, 9, 1, Inventory.BagContainer, 2, 0x7A00_DEAD, 1, false)),
                "TransferChest" => ((ushort)0x16, Transfer(3, 0, 0, 1, Inventory.BagContainer, 2, stone.Id, 40, false, 0x7A00_C4E5)),
                "TransferTrailing" => ((ushort)0x16, Transfer(1, Inventory.BagContainer, 9, 1, Inventory.BagContainer, 2, stone.Id, 40, false).Concat(new byte[] { 7, 7 }).ToArray()),
                "TransferShort" => ((ushort)0x16, U32(1).Concat(U32(Inventory.BagContainer)).ToArray()),
                "TooltipInstance" => ((ushort)0x0F, U64(0x7A00_DEAD)),
                "TooltipFull" => ((ushort)0x10, U64(0x7A00_DEAD)),
                "TooltipDefinition" => ((ushort)0x11, U32(0x7A99)),
                "TooltipShort" => ((ushort)0x0F, new byte[] { 1, 2 }),
                "TooltipKnownDefinition" => ((ushort)0x11, U32(Tooltipped).Concat(new byte[] { 1 }).ToArray()),
                "TooltipKnownInstance" => ((ushort)0x0F, U32(1).Concat(U64(Me)).Concat(U64(known)).ToArray()),
                "Delete" => ((ushort)0x0B, U64(stone.Id).Concat(U32(10)).Concat(U32(0)).ToArray()),
                "DeleteUnknown" => ((ushort)0x0B, U64(0x7A00_DEAD).Concat(U32(1)).Concat(U32(0)).ToArray()),
                "DeleteShort" => ((ushort)0x0B, U64(stone.Id)),
                "ToggleAutoResupply" => ((ushort)0x0D, U64(potion.Id).Concat(new byte[] { 1 }).ToArray()),
                "ToggleShort" => ((ushort)0x0D, U64(potion.Id)),
                "Rearrange" => ((ushort)0x0E, U32(Inventory.BagContainer).Concat(U32(2)).Concat(U32(0)).Concat(U64(stone.Id))
                    .Concat(U32(1)).Concat(U64(potion.Id)).ToArray()),
                "RearrangeShort" => ((ushort)0x0E, U32(Inventory.BagContainer)),
                "EquipByGuid" => ((ushort)0x03, U64(stone.Id).Concat(U32(0)).Concat(U32(2)).ToArray()),
                "EquipByGuidShort" => ((ushort)0x03, U64(stone.Id)),
                "EquippedRemove" => ((ushort)0x02, U32(2).Concat(U32(0)).ToArray()),
                "EquippedRemoveShort" => ((ushort)0x02, new byte[] { 2 }),
                "Activate" => ((ushort)0x15, U64(stone.Id)),
                "ActivateUnknown" => ((ushort)0x15, U64(0x7A00_DEAD)),
                "ActivateShort" => ((ushort)0x15, U32(1)),
                "EquipByItemRecord" => ((ushort)0x08, U32(0)),
                "OverflowAbsorb" => ((ushort)0x1C, Array.Empty<byte>()),
                "UnknownSub" => ((ushort)0x06, U32(1)),
                _ => throw new ArgumentException(name),
            };
            FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.InventoryBase, BitConverter.GetBytes(sub).Concat(body).ToArray()));
            Golden.MatchPackets($"Packets/Inventory/Request-{name}", FakeWorld.Drain(player),
                $"What the player is sent for InventoryBase 0x2D sub 0x{sub:X}, case {name} (InventoryGoldenTests).");
        }

        public static IEnumerable<object[]> Sends => new[] { "Refuse", "GrowBag", "GrowVoxelStorage" }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Sends))]
        public void Send_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            (WorldSession player, _, _, CharacterItemModel expander) = Player(world);
            switch (name)
            {
                case "Refuse":
                    ItemUses.Refuse(player.Player, 568756);
                    break;
                case "GrowBag":
                    Private.Call(typeof(ItemUses), "Expand", player, expander, ("Bag", 0x7A2Du, 60u, 10u, 200u, Inventory.BagContainer));
                    break;
                case "GrowVoxelStorage":
                    Private.Call(typeof(ItemUses), "Expand", player, expander, ("Voxels", 0x7A2Eu, 1000u, 500u, 9000u, uint.MaxValue));
                    break;
                default:
                    throw new ArgumentException(name);
            }
            Golden.MatchPackets($"Packets/Inventory/Send-{name}", FakeWorld.Drain(player),
                $"InventoryBase 0x2D send, case {name} (InventoryGoldenTests).");
        }

        private const string GrapplingHookWhy =
            "InventoryBase 0x2D sub 0x18 GrapplingHookEquipped {bool} as the first ClientIsReady sends it (Game/Sessions/ZoneIn.cs; InventoryGoldenTests).";

        /// <summary>
        /// The Inventory packet of the zone-in burst (ZoneIn.ClientIsReady, lane L12's site), sub 0x18 alone, as a whole
        /// wire packet: the bytes the sub's model is pinned against.
        /// </summary>
        [Fact]
        public void ZoneIn_GrapplingHookEquipped_MatchesTheGolden()
        {
            List<byte[]> sent;
            using (var world = new PlayerGoldenWorld())
            {
                WorldSession player = world.LoggedIn(PlayerGoldenWorld.Alpha);
                ZoneIn.ClientIsReady(player.Player);
                sent = FakeWorld.Drain(player);
            }
            List<byte[]> hook = sent.Where(p => p.Length >= 4 && (p[0] | p[1] << 8) == 0x2D && (p[2] | p[3] << 8) == 0x18).ToList();
            Assert.Single(hook);
            Golden.MatchPackets("Packets/Inventory/Send-GrapplingHookEquipped", hook, GrapplingHookWhy);
        }

        /// <summary>The model of sub 0x18 (<see cref="InventoryGrapplingHookEquipped"/>, its default) sends exactly the zone-in packet.</summary>
        [Fact]
        public void Model_GrapplingHookEquipped_IsTheZoneInPacket()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Me, "Hooked");
            FakeWorld.Drain(player);
            player.Send(new InventoryGrapplingHookEquipped());
            Golden.MatchPackets("Packets/Inventory/Send-GrapplingHookEquipped", FakeWorld.Drain(player), GrapplingHookWhy);
        }

        /// <summary>TransferItem as the client writes it: destination {u32 owner type, u32 container, u32 slot, [u64 owner
        /// for owner types 2, 3, 5]}, source {u32 owner type, u32 container, u32 slot}, u64 guid, u32 quantity, bool swap.</summary>
        private static byte[] Transfer(uint toOwner, uint toContainer, uint toSlot, uint fromOwner, uint fromContainer, uint fromSlot,
            ulong guid, uint count, bool swap, ulong ownerGuid = 0)
        {
            var bytes = new List<byte>();
            foreach (uint v in new[] { toOwner, toContainer, toSlot })
                bytes.AddRange(U32(v));
            if (toOwner is 2 or 3 or 5)
                bytes.AddRange(U64(ownerGuid));
            foreach (uint v in new[] { fromOwner, fromContainer, fromSlot })
                bytes.AddRange(U32(v));
            bytes.AddRange(U64(guid));
            bytes.AddRange(U32(count));
            bytes.Add((byte)(swap ? 1 : 0));
            return bytes.ToArray();
        }

        private static byte[] U32(uint v) => BitConverter.GetBytes(v);

        private static byte[] U64(ulong v) => BitConverter.GetBytes(v);
    }
}

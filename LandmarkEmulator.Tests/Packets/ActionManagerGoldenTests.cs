// ActionManagerGoldenTests.cs: the request goldens of the ActionManager family (ActionManagerBase 0x9A, u8 sub, the
// hotbar), recorded on the code before the family got its models (rewrite Phase 4 lane L5, commit A of the per-family
// recipe, docs/packets/recipe.md).
namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// What a player is sent for each ActionManager request, fed through the receive path, as whole wire packets
    /// (<c>Golden/Packets/ActionManager/Request-&lt;case&gt;.hex</c>):
    /// <list type="bullet">
    ///   <item>sub 2 SetSlot {u32 bar, u32 slot, u32 type, u64 value}: an item definition (type 1), an own item (type
    ///     2), an empty slot (type 0), refused ones (a bar out of range, an unknown definition, a foreign item, an
    ///     unknown type), an over-long body and a short one (19 bytes: unanswered, nothing sent);</item>
    ///   <item>sub 1 ClearSlot {u32 bar, u32 slot}, its over-long and short forms;</item>
    ///   <item>sub 3 DefaultSlot {u32 bar, u32 slot} and sub 4 DefaultAllSlots {} (nothing sent; the saved choice is
    ///     forgotten), sub 3 short, and an unknown sub (5).</item>
    /// </list>
    /// The confirmation, ActionManagerUpdateSlot (wire 9A 00 05), is sent by the Player (Player.ActionBar.cs).
    /// </summary>
    public sealed class ActionManagerGoldenTests
    {
        private const uint Potion = 0x7A01;
        private const ulong Me = 0x7A30_0001;

        public static IEnumerable<object[]> Requests => new[]
        {
            "SetDefinition", "SetItem", "SetEmpty", "SetBadBar", "SetUnknownDefinition", "SetForeignItem", "SetBadType",
            "SetTrailing", "SetShort", "Clear", "ClearTrailing", "ClearShort", "Default", "DefaultShort", "DefaultAll",
            "UnknownSub",
        }.Select(c => new object[] { c });

        [Theory]
        [MemberData(nameof(Requests))]
        public void Request_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            world.Define(new ItemDefinitionManager.ItemDefinition { Id = Potion, MaxStack = 20 });
            CharacterItemModel potion = FakeWorld.Item(Potion, 5, slot: 3);
            WorldSession player = world.Session(Me, "Hotbar", potion);
            FakeWorld.Drain(player);
            (byte sub, byte[] body) = name switch
            {
                "SetDefinition" => ((byte)2, Slot(1, 3, 1, Potion)),
                "SetItem" => ((byte)2, Slot(0, 9, 2, potion.Id)),
                "SetEmpty" => ((byte)2, Slot(1, 4, 0, 0)),
                "SetBadBar" => ((byte)2, Slot(7, 0, 1, Potion)),
                "SetUnknownDefinition" => ((byte)2, Slot(0, 0, 1, 0x7A99)),
                "SetForeignItem" => ((byte)2, Slot(0, 0, 2, 0x7A00_0000_0001)),
                "SetBadType" => ((byte)2, Slot(0, 0, 9, 0)),
                "SetTrailing" => ((byte)2, Slot(0, 1, 1, Potion).Concat(new byte[] { 1, 2, 3 }).ToArray()),
                "SetShort" => ((byte)2, Slot(0, 1, 1, Potion)[..19]),
                "Clear" => ((byte)1, Pair(1, 3)),
                "ClearTrailing" => ((byte)1, Pair(1, 3).Concat(new byte[] { 9, 9 }).ToArray()),
                "ClearShort" => ((byte)1, Pair(1, 3)[..7]),
                "Default" => ((byte)3, Pair(1, 3)),
                "DefaultShort" => ((byte)3, new byte[] { 1 }),
                "DefaultAll" => ((byte)4, Array.Empty<byte>()),
                "UnknownSub" => ((byte)5, Pair(1, 3)),
                _ => throw new ArgumentException(name),
            };
            FakeWorld.FeedUnchecked(player, ZoneWire.Of(ZoneMessageOpcode.ActionManagerBase, new[] { sub }.Concat(body).ToArray()));
            Golden.MatchPackets($"Packets/ActionManager/Request-{name}", FakeWorld.Drain(player),
                $"What the player is sent for ActionManager 0x9A sub {sub}, case {name} (ActionManagerGoldenTests).");
        }

        private static byte[] Pair(uint bar, uint slot) => BitConverter.GetBytes(bar).Concat(BitConverter.GetBytes(slot)).ToArray();

        private static byte[] Slot(uint bar, uint slot, uint type, ulong value)
            => Pair(bar, slot).Concat(BitConverter.GetBytes(type)).Concat(BitConverter.GetBytes(value)).ToArray();
    }
}

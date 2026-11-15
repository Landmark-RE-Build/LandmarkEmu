// EquipmentGoldenTests.cs: the send-site goldens of EquipmentBase 0xCB (u8 sub, S→C: SetCharacterEquipmentSlot 2 and
// UnsetCharacterEquipmentSlot 3), recorded on the code before the family moved onto its models (rewrite Phase 4 lane
// L10, commit A of the per-family recipe, docs/packets/recipe.md).

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// EquipmentBase 0xCB as the player is sent it: <c>Golden/Packets/Equipment/World-&lt;case&gt;.hex</c> holds the whole
    /// wire packets. The slot records are built the way the Player's appearance code builds them
    /// (<c>Player.Appearance.cs</c>: a worn item, a weapon with its glow, a quiver on the off hand that replaces what is
    /// there, an empty model) and queued with the session's send alias; the unset carries the profile, the character and
    /// the slot.
    /// </summary>
    public sealed class EquipmentGoldenTests
    {
        private const ulong Guid = 0x7D80_0501;

        [Fact]
        public void World_SetSlot_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Wearer");
            player.EnqueueMessage(new EquipmentSetCharacterEquipmentSlot
            {
                ProfileId = 5, CharacterGuid = Guid, EquipSlotId = 8, ItemGuid = 0x5000_0101,
                ModelName = "Armor_Chest_Iron.adr", TextureAlias = "Iron", TintAlias = "Default", TintId = 12,
            });
            player.EnqueueMessage(new EquipmentSetCharacterEquipmentSlot
            {
                ProfileId = 5, CharacterGuid = Guid, EquipSlotId = 2, ItemGuid = 0x5000_0102,
                ModelName = "Weapon_Bow_01.adr", CompositeEffect = 11824,
            });
            player.EnqueueMessage(new EquipmentSetCharacterEquipmentSlot
            {
                ProfileId = 5, CharacterGuid = Guid, EquipSlotId = 2, ItemGuid = 0x5000_0103,
                ModelName = "Quiver_01.adr", AttachmentSlot = 11, ReplaceIfOccupied = true,
            });
            player.EnqueueMessage(new EquipmentSetCharacterEquipmentSlot { ProfileId = 5, CharacterGuid = Guid, EquipSlotId = 4 });
            Golden.MatchPackets("Packets/Equipment/World-SetSlot", FakeWorld.Drain(player),
                "EquipmentBase 0xCB sub 2 SetCharacterEquipmentSlot as the player is sent it (EquipmentGoldenTests).");
        }

        [Fact]
        public void World_UnsetSlot_MatchesTheGolden()
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Wearer");
            player.EnqueueMessage(new EquipmentUnsetCharacterEquipmentSlot { ProfileId = 5, CharacterGuid = Guid, EquipSlotId = 2 });
            Golden.MatchPackets("Packets/Equipment/World-UnsetSlot", FakeWorld.Drain(player),
                "EquipmentBase 0xCB sub 3 UnsetCharacterEquipmentSlot as the player is sent it (EquipmentGoldenTests).");
        }
    }
}

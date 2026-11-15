// WorldEntry.cs: the login packets a zone connect sends ahead of the item definitions list and SendSelf (rewrite step
// P3f, B11; docs/refactor-plan.md "The Player entity"): the zone details, the initialisation parameters, the game
// settings, the three reference data packets and the skill base. Moved verbatim from WorldSession.OnCharacterLogin,
// which calls it after the Player has loaded the character. The reference data comes from the definitions (step S5); the
// hex literals became the packets' models in step W3.2 (the captures' values are in the models).

namespace LandmarkEmulator.WorldServer.Game.Sessions
{
    /// <summary>The login packet sequence of a zone connect (see the file header).</summary>
    public static class WorldEntry
    {
        /// <summary>
        /// The SendZoneDetails body of the live 406 capture (<see cref="SendZoneDetails.Live406"/>: zone
        /// OpenBetaGeometry_406 (type 5), Sky.xml, world 2, and continent 406's settings and bitmaps, the fields named in
        /// SendZoneDetails / ContinentDefinition), serialized once. Also the source of the zone name and continent for
        /// <see cref="Game.World.Teleport"/>'s re-zoning (Game.World.Landscapes reads it back into a model).
        /// </summary>
        public static readonly byte[] ZoneDetails = ZonePacket.Of(SendZoneDetails.Live406()).Data;

        /// <summary>
        /// Queues the login packets, in this order: SendZoneDetails (the character's landscape),
        /// InitializationParameters, ClientGameSettings, ReferenceDataItemClassDefinitions,
        /// ReferenceDataItemCategoryDefinitions, ReferenceDataProfileDefinitions and the skill definitions (Skill 0xBC sub 5,
        /// LoadSkillDefinitionManager). The character is loaded
        /// (<see cref="Player.Load"/>) and placed (the closed event island, the Pioneer lands) before;
        /// <see cref="Inventory.ItemDefinitionManager.SendLoginList"/> and SendSelf follow.
        /// </summary>
        public static void SendLoginPackets(Player player)
        {
            player.Send(Game.World.Landscapes.ZoneDetailsOf(player.Character.ZoneId));

            // Setup Player, Send Packets, etc.
            player.Send(InitializationParameters.Live());
            // The live capture's settings, as they are (fields named in the model).
            player.Send(ClientGameSettings.Live());
            // The reference data: bodies made once from the definitions (the item class list is empty, four zero bytes).
            player.Send(ReferenceDataItemClassDefinitions.Of(Defs.ItemClassesBody));
            player.Send(ReferenceDataItemCategoryDefinitions.Of(Defs.ItemCategoriesBody));
            player.Send(ReferenceDataProfileDefinitions.Of(Defs.ProfileDefinitionsBody));
            // The skill definitions live sent (Skill 0xBC sub 5, LoadSkillDefinitionManager; layout in the model).
            player.Send(SkillLoadSkillDefinitionManager.Live());
        }
    }
}

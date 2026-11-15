// Interactions.cs: what a player's click on a world entity does (rewrite step H3b; docs/refactor-plan.md "Handlers"):
// Command 0x1E InteractRequest's chain from a reward chest to a story creature, and the answer to a dialog question
// (Prop 0xED PropPacketDialogResponse). Moved verbatim from Network/Handlers/Core/CommandHandler and PropHandler, which
// call them.

namespace LandmarkEmulator.WorldServer.Game.Fixtures
{
    /// <summary>A player's interaction with a world entity: <see cref="Interact"/>, <see cref="DialogResponse"/>.</summary>
    public static class Interactions
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        /// <summary>
        /// InteractRequest (Command 0x1E sub 9 {u64 guid}): the first of these that the entity is wins: a reward chest (looted
        /// in Play Mode, before the site access check), then, with site access, a crafting station's window, a chest, a
        /// vendor, a vault, a mailbox, the barbershop, the Spire's resupply chest or Portal Crystal, a loot chest, an
        /// outpost chest or crystal, an underground portal crystal, a readable prop, a story-tool switch, a world NPC, a
        /// story creature.
        /// </summary>
        public static void Interact(Player session, ulong guid)
        {
            uint station = Game.Fixtures.Props.StationAt(guid);
            if (Game.Items.RewardChests.Click(session, guid))
                return;                           // a reward chest: looted in Play Mode by visitors (before site access)
            if (!Game.Fixtures.Props.MayUse(session, guid))
            {
                // "No Touching": visitors may look around and talk with creatures but use nothing.
                log.Info($"{session.CharacterName} may not use prop 0x{guid:X} (site access).");
                return;
            }
            if (station != 0)
                Game.Production.CraftingStations.OpenWindow(session, station, guid);
            else if (Game.Fixtures.Chests.IsChest(guid))
                Game.Fixtures.Chests.Interact(session, guid);
            else if (Game.Economy.Vendors.IsVendor(guid))
                Game.Economy.Vendors.Open(session, guid);
            else if (Game.Items.Vaults.IsVault(guid))
                Game.Items.Vaults.Open(session, guid);
            else if (Game.World.Spire.IsMailbox(guid) || Game.Fixtures.Props.IsMailbox(guid))
                Game.Social.Mail.OpenFor(session);
            else if (Game.World.Spire.IsBarber(guid) || Game.Fixtures.Props.IsParlor(guid))
                Game.ClientUi.ClientLua.Run(session, "CharacterCustomization.StartCustomization");
            else if (Game.World.Spire.IsResupplyChest(guid))
                Game.World.Spire.UseResupplyChest(session);
            else if (Game.World.Spire.IsCrystal(guid))
                // The Spire's Portal Crystal: the player stands at the hub (Spire menu: World / Local Travel).
                Game.World.WarpNetwork.ActivateTerminal(session, Game.World.WarpNetwork.HubNodeOn(session.ZoneId), false);
            else if (Game.Fixtures.LootChests.IsChest(guid))
                Game.Fixtures.LootChests.OpenChest(session, guid);
            else if (Game.World.Outposts.IsChest(guid))
                Game.World.Outposts.OpenChest(session, guid);
            else if (Game.World.Outposts.IsCrystal(guid))
                Game.World.Outposts.UseCrystal(session, guid);
            else if (Game.World.WarpNetwork.NodeOf(guid) is ulong node and not 0)
                // An underground portal crystal: straight to the Local Travel map from there.
                Game.World.WarpNetwork.ActivateTerminal(session, node, true);
            else if (Game.Fixtures.Props.IsReadable(guid))
                // A sign / book / scroll with text: its text window for the reader.
                Game.Fixtures.Props.Read(session, guid);
            else if (Game.Games.StoryTools.Click(session, guid))
            {
                // A story-tool switch (flips in Play Mode).
            }
            else if (Game.Npc.WorldNpcs.Click(session, guid))
            {
                // A world NPC (Game.Npc.WorldNpcs): dialogue / quest offer.
            }
            else if (Game.Games.StoryTools.ClickCreature(session, guid))
            {
                // A story creature: its spawner's "clicked" Links.
            }
            else
                log.Debug($"{session.CharacterName} interacted with 0x{guid:X}, which has no interaction.");
        }

        /// <summary>
        /// A dialog question answered (Prop 0xED sub 0x1D PropPacketDialogResponse {u64 question id, bool accepted}): the
        /// world NPC that asked it, else the story tools.
        /// </summary>
        public static void DialogResponse(Player session, ulong questionId, bool accepted)
        {
            if (!Game.Npc.WorldNpcs.DialogResponse(session, questionId, accepted))
                Game.Games.StoryTools.DialogResponse(session, questionId, accepted);
        }
    }
}

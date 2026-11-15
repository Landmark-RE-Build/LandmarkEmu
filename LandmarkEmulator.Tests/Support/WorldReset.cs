namespace LandmarkEmulator.Tests.Support
{
    /// <summary>
    /// Puts the game's run-time statics back to their start-up values (docs/refactor-plan.md, step 1a-det): the
    /// state of the running game that the server keeps in static fields (per session, per character, per entity),
    /// its timers and its id counters. Each module owns its own reset, beside its statics, in a
    /// <c>&lt;Class&gt;.TestReset.cs</c> file of the product code (an internal <c>ResetForTests()</c>); this class only
    /// calls them all, in a fixed order. <c>FakeWorld.Reset()</c> runs it, after installing the clock it wants, so
    /// timers restart from that clock.
    ///
    /// <para>Every <c>*.TestReset.cs</c> file must be called here: <c>Architecture/TestResetTests</c> checks it. When a
    /// module gains run-time statics, add them to its reset file (or create one) and add the call.</para>
    /// </summary>
    internal static class WorldReset
    {
        /// <summary>Calls every module's <c>ResetForTests()</c>.</summary>
        public static void ResetAll()
        {
            global::LandmarkEmulator.EnvServer.Terrain.OreVeins.ResetForTests();
            global::LandmarkEmulator.EnvServer.Terrain.TerrainEdits.ResetForTests();
            global::LandmarkEmulator.EnvServer.Terrain.TerrainLod.ResetForTests();
            global::LandmarkEmulator.EnvServer.Terrain.TerrainStore.ResetForTests();
            global::LandmarkEmulator.EnvServer.Terrain.VoxelOwnership.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Characters.CharacterDeletion.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Characters.EmoteHolster.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Characters.Emotes.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Characters.Portraits.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Characters.Preferences.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.ClientUi.ClientFixes.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.ClientUi.ClientLua.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.ClientUi.WebPages.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.Abilities.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.BlockStance.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.Buffs.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.DeadBodies.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.Encounters.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.Gear.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.GearStats.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.Grief.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.Health.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.HeroicMovement.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.MovementEffects.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.Projectiles.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.Statuses.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.WeaponAttacks.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Combat.WeaponCombat.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Construction.BuildModeHolster.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Construction.Building.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Construction.DesignMaterials.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Construction.TemplateInstances.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Construction.Templates.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Construction.VoxelDestruction.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Construction.WorldEditing.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Economy.Commerce.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Economy.Contests.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Economy.Gallery.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Economy.Store.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Economy.StoreBundles.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Economy.Vendors.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Entities.TransientIds.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Fixtures.Chests.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Fixtures.Fireworks.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Fixtures.LootChests.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Fixtures.PropEffects.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Fixtures.PropLimits.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Fixtures.PropSettings.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Fixtures.Props.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Games.AreaDefinitions.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Games.InstancedGames.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Games.StoryTools.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Inventory.ItemDefinitionManager.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Items.Consumables.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Items.InventoryFilters.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Items.OverflowExpiry.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Items.RewardChests.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Items.Unlocks.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Items.Vaults.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Npc.Creatures.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Npc.LootPinatas.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Npc.Pets.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Npc.WorldNpcs.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Operations.Admin.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Operations.AdminCommands.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Operations.AdminMonitor.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Operations.DevCommands.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Operations.Kicks.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Operations.ServerHeartbeat.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Operations.ServiceStatuses.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Operations.Shutdown.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Operations.Telemetry.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Production.Crafting.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Production.Gathering.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Progression.Achievements.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Progression.DailyGoals.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Progression.Entitlements.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Progression.Membership.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Sessions.Afk.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Sessions.Pacing.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Sessions.PlayerManager.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Sites.Claims.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Social.ChatRooms.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Social.Friends.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Social.Groups.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Social.Guilds.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Social.Ignores.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Social.Mail.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Social.PublicChannels.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Social.RemoteMail.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Social.RemoteSocialService.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Social.ShowcaseFollow.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Social.Trades.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.Terrain.ZoneTerrain.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.CavernArrivalGuard.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.Caves.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.Graveyards.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.LandmarksOfLandmark.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.OutpostSites.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.Outposts.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.Pathing.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.SafeEject.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.Spire.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.Teleport.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.TeleportRequests.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.TravelQueue.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.WarpNetwork.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.World.WorldClock.ResetForTests();
            global::LandmarkEmulator.WorldServer.Game.WorldChannel.RemoteCommerceService.ResetForTests();
            global::LandmarkEmulator.WorldServer.Network.GatewayLink.ResetForTests();
            global::LandmarkEmulator.WorldServer.Network.MovementFanout.ResetForTests();
            global::LandmarkEmulator.WorldServer.Network.OpcodeStats.ResetForTests();
            global::LandmarkEmulator.WorldServer.Network.ZoneSessions.ResetForTests();
            global::LandmarkEmulator.WorldServer.Network.Handlers.TerrainHandler.ResetForTests();
            global::LandmarkEmulator.WorldServer.Network.Handlers.VoiceHandler.ResetForTests();
        }
    }
}

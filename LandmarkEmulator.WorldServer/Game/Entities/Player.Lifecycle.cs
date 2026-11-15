// Player.Lifecycle.cs: part of the partial class Player (main file: Player.cs).
//
// The player's life on its connection: loading the character (one load list for the login and the re-attach), the
// re-attach of a connection the gateway held, the two points of each tick around the sends (the re-attach re-zone
// before, the periodic save after), and leaving the world. Moved from WorldSession.Character.cs and
// WorldSession.Network.cs in rewrite step P3f (docs/refactor-plan.md "The Player entity"); the session's
// OnCharacterLogin, OnReattach, Flush and LinkClosed call them at the points where that code ran.

namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public partial class Player
    {
        /// <summary>
        /// Binds the player to its character, for the login (WorldSession.OnCharacterLogin) and the re-attach
        /// (<see cref="OnReattach"/>) alike, in this order: the record, the unlocks, the inventory, the learned recipes,
        /// the achievements, the world NPCs' state for the character, the preference document and the inventory filters.
        /// </summary>
        internal void Load(CharacterModel model)
        {
            Character = model;
            Game.Items.Unlocks.Load(model.Id);
            Inventory = new Game.Inventory.Inventory(model);
            LearnedRecipes = Game.Production.RecipeBook.LoadLearned(model.Id);
            Game.Progression.Achievements.LoadCharacter(model.Id);
            Game.Npc.WorldNpcs.LoadCharacter(model.Id);
            PreferenceXml = Game.Characters.Preferences.Load(model.Id);
            InventoryFilters = Game.Items.InventoryFilters.Load(model.Id);
        }

        /// <summary>
        /// The gateway re-attached a connection it held while this zone was away (AttachConnection with isReattach,
        /// gateway-service.md §3.5): the client is still in the world with its own SendSelf, UI and inventory view, and
        /// the entities and terrain of the zone that went away. The character is loaded as at login, without the login
        /// packets; the session counts as past its first ClientIsReady; and as soon as the client reports where it is
        /// (or after <see cref="ReattachWait"/>, at the saved position) it is re-zoned there. ClientBeginZoning makes the
        /// client build a fresh terrain engine and drop every entity except the player (FUN_142ee4930, docs/terrain.md
        /// "Long teleports"), and its ClientIsReady then gets the zone's entities again (ZoneIn.ClientIsReady,
        /// re-zone path).
        /// </summary>
        public void OnReattach(CharacterModel model, bool transfer = false, ulong arriveNear = 0, ulong joinGame = 0,
            Internal.WorldSpot returnTo = default, Internal.WorldSpot arriveAt = default,
            Internal.CavernTripKind cavernTrip = Internal.CavernTripKind.None)
        {
            transferCavernTrip = transfer ? cavernTrip : Internal.CavernTripKind.None;
            transferArriveNear = transfer ? arriveNear : 0;
            transferJoinGame = transfer ? joinGame : 0;
            transferReturnTo = transfer ? returnTo : default;
            transferArriveAt = transfer ? arriveAt : default;
            Load(model);
            BuildSendToSelfPacket(send: false);
            // An arrival from another world replaces any older session of the character here at once. Not a re-attach
            // after a zone restart: the gateway re-attaches every held connection, and of two of one character (a dead
            // client not yet timed out and its new login) only the live one will report ready — PlayerManager.Enter then
            // drops the other.
            if (transfer)
                Game.Sessions.PlayerManager.ReplaceOlderSessions(this);
            ReadySent = true;
            MotdSent = true;
            BuildHudReset = true;
            WorldReady = true;
            LoadingScreenDown = true;
            transferArrival = transfer;
            if (transfer)
            {
                // From another world's zone (cross-world travel, B.10): straight to the landscape it saved, as the Landscapes
                // window's travel does here (its Spire), not where the client still thinks it is.
                reattachRezoneDue = GameClock.UtcNow;
                log.Info($"{model.Name} arrives from another world for landscape {model.ZoneId}.");
                return;
            }
            reattachRezoneDue = GameClock.UtcNow + ReattachWait;
            log.Info($"{model.Name} re-attached after a zone restart; re-zoning once the client reports its position.");
        }

        /// <summary>
        /// The session's tick (WorldSession.Flush), after the queued events and before anything is sent: the re-attach
        /// re-zone once it is due.
        /// </summary>
        internal void TickBeforeSend()
        {
            if (reattachRezoneDue is DateTime due && GameClock.UtcNow >= due)
                ReattachRezone();
        }

        /// <summary>The session's tick (WorldSession.Flush), after the sends: the position and the played time are saved now and then.</summary>
        internal void TickAfterSend()
        {
            if (sinceLastPositionSave.Elapsed >= PositionSaveInterval)
            {
                if (positionDirty)
                    SavePosition();   // restarts the interval
                else
                    sinceLastPositionSave.Restart();
                SavePlayedTime();
            }
        }

        /// <summary>
        /// The connection is gone (WorldSession.LinkClosed, after the player left the zone and the player list): the
        /// position and the played time are saved.
        /// </summary>
        internal void LeftWorld()
        {
            SavePosition();
            SavePlayedTime(leaving: true);
        }
    }
}

// WorldSession.Character.cs: part of the partial class WorldSession (main file: WorldSession.cs).
//
// The gateway's two ways of binding this session to its character: the login with a character loaded
// (OnCharacterLogin: the Player loads it, the login packets, the item list, SendSelf) and the re-attach of a held
// connection (OnReattach, the Player's). The character's state and its saves are the Player's since rewrite steps
// P3a-P3f (docs/refactor-plan.md "The Player entity").

namespace LandmarkEmulator.WorldServer.Network
{
    public partial class WorldSession
    {
        /// <summary>The gateway attached the connection with this character loaded (AttachConnection).</summary>
        public void OnCharacterLogin(CharacterModel model)
        {
            // A login during a shutdown (Play pressed just before the login server heard) loads as usual and is sent
            // back once in the world (Game.Operations.Shutdown.SendPlayersToCharacterSelect): a relogin session before the client
            // has the world crashes it as it starts the relogin (2026-10-14).
            Player.Load(model);
            //EnqueueMessage((ZoneMessageOpcode)0x16015A04, File.ReadAllBytes("packets\\25-unknown").AsSpan().Slice(4).ToArray());
            Game.World.Landscapes.LeaveClosedEventIsland(model);   // the Events world switched islands since the last login
            Game.Sites.Pioneer.LeaveOldLand(model);   // saved on an old Pioneer land (417-421): to their site or the new land
            Game.Sites.Pioneer.Settle(model);   // a brand-new character starts on its own site on a Pioneer land
            Game.Sessions.WorldEntry.SendLoginPackets(Player);
            Game.Inventory.ItemDefinitionManager.SendLoginList(Player);

            Player.BuildSendToSelfPacket();
            // An older session of this character still in the world (its client crashed, was killed or lost the network
            // and hasn't timed out yet) goes now, not when this client has finished loading: the others stop seeing the
            // dead one at once.
            Game.Sessions.PlayerManager.ReplaceOlderSessions(Player);
        }

        /// <summary>
        /// The gateway re-attached a connection it held while this zone was away (AttachConnection with isReattach): the
        /// player is re-attached (<see cref="Game.Entities.Player.OnReattach"/>, where the re-attach is described).
        /// </summary>
        public void OnReattach(CharacterModel model, bool transfer = false, ulong arriveNear = 0, ulong joinGame = 0,
            Internal.WorldSpot returnTo = default, Internal.WorldSpot arriveAt = default,
            Internal.CavernTripKind cavernTrip = Internal.CavernTripKind.None)
            => Player.OnReattach(model, transfer, arriveNear, joinGame, returnTo, arriveAt, cavernTrip);
    }
}

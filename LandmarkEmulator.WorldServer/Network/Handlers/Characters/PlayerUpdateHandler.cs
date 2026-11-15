// PlayerUpdateHandler.cs: the PlayerUpdate 0x26 requests (a cross-module family). PlayerHandler renamed, with the
// PlayerUpdate subs of MiscHandler and InteractionHandler added unchanged (rewrite step H3a, docs/refactor-plan.md
// "Handlers"). The family's own lane (L10) keeps this main file; a sub another lane owns
// (tools/refactor/packet-owners.tsv) has its handler in a part file in that lane's folder, moved unchanged in the
// pre-Phase-4 fixups: Combat/PlayerUpdateHandler.Combat.cs (Respawn), Fixtures/PlayerUpdateHandler.Fixtures.cs
// (SetEnabled). Phase 4 lane L10 moved this file's subs onto their new-form models (docs/packets/recipe.md), and
// Phase 5 wave D the last two, Loading 0x6C and FullCharacterDataRequest 0x5E; the part files' subs are on their
// new-form models too (PlayerUpdateRespawn, PlayerUpdateSetEnabledFromClient), so no PlayerUpdate request is on the
// legacy path.

using LandmarkEmulator.WorldServer.Game;

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>
    /// PlayerUpdate 0x26 requests (a u32 sub, as ZoneFamilies says): respawning after death, effects, languages, a
    /// temporary look, safe eject, emotes, revival, the full data of an entity the client only knows in lightweight
    /// form, interaction info, the loading screen, the bio and key bindings. Respawn and SetEnabled are in the part
    /// files of their lanes (Combat, Fixtures).
    /// </summary>
    public static partial class PlayerUpdateHandler
    {
        private static readonly NLog.ILogger log = NLog.LogManager.GetCurrentClassLogger();

        /// <summary>
        /// RequestStripEffect: the player drops one of their own effects (same as the buff bar's cancel button). The body
        /// is the effect id (u32; a u64 key form is accepted too).
        /// </summary>
        [ZoneMessageHandler]
        public static void HandleRequestStripEffect(WorldSession session, PlayerUpdateRequestStripEffect request)
        {
            if (!request.Truncated)
                Game.Combat.Buffs.Cancel(session.Player, request.Effect);
        }

        /// <summary>PreferredLanguages: kept on the session (chat language), logged.</summary>
        [ZoneMessageHandler]
        public static void HandlePreferredLanguages(WorldSession session, PlayerUpdatePreferredLanguages request)
        {
            if (!request.Truncated)
                session.Player.PreferredLanguages = request.Languages;
            log.Info($"{session.Player.CharacterName} prefers languages 0x{session.Player.PreferredLanguages:X}.");
        }

        /// <summary>
        /// RemoveTemporaryAppearance: the player drops a temporary look (an admin's /setmodel, Game.Characters.TemporaryAppearance).
        /// Everyone on the landscape is told (S→C 0x0A {u64 character}; 0.695 case 9 → FUN_142eca480 restores the normal
        /// appearance) and later arrivals no longer get it.
        /// </summary>
        [ZoneMessageHandler]
        public static void HandleRemoveTemporaryAppearance(WorldSession session, PlayerUpdateRemoveTemporaryAppearanceRequest request)
            => Game.Characters.TemporaryAppearance.Clear(session.Player);

        /// <summary>SafeEject: the client was launched (see <see cref="Game.World.SafeEject"/>); bit 26 is cleared when it lands.</summary>
        [ZoneMessageHandler]
        public static void HandleSafeEject(WorldSession session, PlayerUpdateSafeEjectRequest request)
            => Game.World.SafeEject.Report(session.Player, request.Flag);

        /// <summary>EmoteStringById: informational; logged (and the emote's text relayed).</summary>
        [ZoneMessageHandler]
        public static void HandleEmoteStringById(WorldSession session, PlayerUpdateEmoteStringById request)
        {
            log.Info($"{session.Player.CharacterName} EmoteStringById {System.BitConverter.ToString(request.Body)}");
            if (request.TextId is uint text)
                Game.Characters.Emotes.RelayEmoteText(session.Player, text);
        }

        /// <summary>The dead player's answer to ReadyToRevive (see <see cref="Game.Combat.Health.ReadyToReviveResponse"/>).</summary>
        [ZoneMessageHandler]
        public static void HandleReadyToReviveResponse(WorldSession session, PlayerUpdateReadyToReviveResponse request)
            => Game.Combat.Health.ReadyToReviveResponse(session.Player, request);

        /// <summary>
        /// FullCharacterDataRequest (0x26/0x5E {u64 guid}): the client wants the full form of a lightweight entity. Props (placed and
        /// the Spire's) get LightweightToFullProp (collision, interaction; needed before a placed prop can be edited); creatures get
        /// LightweightToFullNpc; other players get LightweightToFullPc (their appearance, stats and equipment).
        /// </summary>
        [ZoneMessageHandler]
        public static void HandleFullCharacterDataRequest(WorldSession session, PlayerUpdateFullCharacterDataRequest request)
        {
            if (Game.Fixtures.Props.SendFull(session.Player, request.Guid) || Game.World.Spire.SendFull(session.Player, request.Guid)
                || Game.World.WarpNetwork.SendFull(session.Player, request.Guid) || Game.World.Outposts.SendFull(session.Player, request.Guid)
                || Game.World.LandmarksOfLandmark.SendFull(session.Player, request.Guid)
                || Game.Fixtures.LootChests.SendFull(session.Player, request.Guid) || Game.World.Graveyards.SendFull(session.Player, request.Guid)
                || Game.Production.Gathering.SendFull(session.Player, request.Guid) || Game.Npc.Creatures.SendFull(session.Player, request.Guid))
                return;

            Player other = PlayerManager.FindByGuid(request.Guid);
            if (other == null || other == session.Player)
            {
                log.Debug($"{session.Player.CharacterName}: full data request for 0x{request.Guid:X} not answered.");
                return;
            }

            session.EnqueueMessage(other.BuildLightweightToFullPc());
            // A stance the player is in (kneel, play dead…), after the full character so the client has the entity; a
            // client sit travels in the LightweightToFullPc's movement itself (Game.Characters.Emotes.IntroducePose).
            Game.Characters.Emotes.IntroducePose(session.Player, other);
        }

        /// <summary>Key binding customisation the client reports; the client keeps its own bindings locally, so
        /// nothing to store yet.</summary>
        [ZoneMessageHandler]
        public static void HandleBindingCustomization(WorldSession session, PlayerUpdateBindingCustomization binding)
        {
        }

        /// <summary>
        /// PlayerUpdate ClientLoading 0x6C {u8}: GameStateLoading's enter sends 1 (FUN_1436abc90; not at login, where the
        /// connection doesn't exist yet), its exit 0 (FUN_1436abd00) when the loading screen drops [P]. Every re-zone shows
        /// the same screen (ClientBeginZoning → run state 0x14 → WaitForWorldReady → StartLoadingScreen → GameState 1;
        /// no 1 when the screen is still up from the load before, ChangeState FUN_1430fc5e0 skips the same state) [P].
        /// A 0 shows this player and the others to each other when the login or re-zone holds them
        /// (<see cref="Game.Sessions.PlayerManager.LoadingScreenLeft"/>; a 0 that belongs to an earlier screen is ignored there).
        /// </summary>
        [ZoneMessageHandler]
        public static void HandleLoading(WorldSession session, PlayerUpdateLoading message)
        {
            if (!message.LoadingScreenGone)
            {
                log.Debug($"{session.Player.CharacterName}: loading screen up.");
                return;
            }
            session.Player.LoadingScreenDown = true;
            Game.Sessions.PlayerManager.LoadingScreenLeft(session.Player);
        }

        /// <summary>
        /// SetPlayerBio (0.695): the player changed their profile text.
        /// </summary>
        [ZoneMessageHandler]
        public static void PlayerSetPlayerBio(WorldSession session, PlayerUpdateSetPlayerBio playerBio)
        {
            // Saved on the character; it comes back in SendSelfToClient and the Inspect reply. No reply: the client
            // expects none.
            session.Player.SetBio(playerBio.Bio);
            log.Debug($"{session.Player.CharacterName} set a bio of {playerBio.Bio.Length} characters.");
        }

        /// <summary>
        /// InteractionInfoRequest (0x26/0x69): the client asks what it can do with flagged entities; answered by
        /// <see cref="Game.Fixtures.Props.SendInteractionInfo"/> (crafting stations are interactable within range).
        /// </summary>
        [ZoneMessageHandler]
        public static void HandleInteractionInfoRequest(WorldSession session, InteractionInfoRequest request)
            => Game.Fixtures.Props.SendInteractionInfo(session.Player, request.Guids);
    }
}

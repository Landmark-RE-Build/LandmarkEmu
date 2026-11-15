// Player.Client.cs: part of the partial class Player (main file: Player.cs).
//
// What this player's client has been told and where it stands: the login and loading flags, the FreeBuild snapshot of
// its SendSelf, and its target. Moved from WorldSession.cs and WorldSession.Character.cs in rewrite step P3e
// (docs/refactor-plan.md "The Player entity"); the initialised ones (ReadySent, FullNpcs, CastKeySeed, TransientId,
// TargetSlots) are in Player.cs.

namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public partial class Player
    {
        /// <summary>
        /// Set once the client has finished loading the world.
        /// </summary>
        public bool WorldReady { get; set; }
        /// <summary>
        /// The client's login loading screen has dropped: its PlayerUpdate ClientLoading {u8 0} (sent by GameStateLoading's
        /// exit, FUN_1436abd00, when HideLoadingscreen changes the game state, FUN_142ce8510) has arrived [P]. That is
        /// 15-25 s after ClientFinishedLoading, which only means WaitForWorldReady is done (FUN_142cc3050) while the
        /// screen stays up for the terrain (ShouldDrop FUN_142d54a00 in run state 0x12) [P, dev log 2026-10-18]. Other
        /// players and this one are shown to each other then (PlayerManager.LoadingScreenLeft). Set on a re-attach: that
        /// client is already in the world.
        /// </summary>
        public bool LoadingScreenDown { get; set; }
        /// <summary>The build mode HUD was put back for this login (ZoneIn.ClientFinishedLoading).</summary>
        public bool BuildHudReset { get; set; }
        /// <summary>The message of the day went out this login.</summary>
        public bool MotdSent { get; set; }

        /// <summary>
        /// The FreeBuild flag this player's client got with its SendSelf (+0x287 BypassClaimPermissions); null before
        /// that. The client keeps it until the next login (FreeBuild is a next-login setting), and with it treats every
        /// material as free, so the server's material rule follows this snapshot, not the live setting
        /// (Building.FreeMaterials). (Set by BuildSendToSelfPacket; the setter is internal on both sides for the session's
        /// test seams, WorldSession.TestSeams.cs.)
        /// </summary>
        public bool? FreeBuildAtLogin { get; internal set; }

        /// <summary>The entity the client last targeted (TargetBase RequestSetTarget), 0 when none.</summary>
        public ulong CurrentTarget { get; set; }
    }
}

// CombatBase 0x24 sub 0x0D (S→C): the time of the last hit and its attacker (rewrite Phase 4 lane L9; written by hand
// in Game/Combat/Health.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CombatLastDamageTime (CombatPacketLastDamageTime), 0x24 sub 0x0D, S→C (reader 0.695 FUN_14331e310, the combat
    /// dispatcher FUN_14331da00 case 0x0C) [P]. Layout: <c>{u64 attacker}</c>. The client (FUN_142e248b0) stamps
    /// GrapplingHook.LastDamageTime with the time of the hit and hands the attacker to the ReticleManager
    /// (FUN_143156ad0): when the attacker is the player's current target the reticle flashes its hit marker
    /// (GameEvents:ShowReticleHitMarker), otherwise it works out the attacker's direction from the camera and puts it in
    /// the next of the three Reticle.HitIndicator1-3 rows ("Value" = degrees), which the HUD's reticle shows as an arrow
    /// fading over Reticle.HitIndicatorFadeTime (1000 ms). Live sent it with every hit a player took, and to the player
    /// who landed a hit with their own guid (Game/Combat/Health.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Combat, CombatSub.LastDamageTime, Direction.ToClient)]
    public sealed class CombatLastDamageTime : ZoneMessage
    {
        public ulong Attacker { get; set; }

        public override void Read(GamePacketReader reader) => Attacker = reader.ReadU64();

        public override void Write(GamePacketWriter writer) => writer.WriteU64(Attacker);
    }
}

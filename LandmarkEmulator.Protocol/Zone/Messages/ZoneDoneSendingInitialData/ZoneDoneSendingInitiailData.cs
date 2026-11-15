// ZoneDoneSendingInitialData 0x11 (S→C, no sub, empty): the end of the initial zone data (rewrite Phase 4 lane L12, the
// per-family recipe in docs/packets/recipe.md; a legacy-form model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketZoneDoneSendingInitialData, family 0x11 without a sub, S→C, empty: the initial zone data is complete. The
    /// zone dispatcher (0.695 FUN_142d1ccf0 case 3) reads nothing and sets one of the three flags WaitForConfirmationPacket
    /// (FUN_142cc5120) waits on, the "initial zone data complete" one [P]. Sent by Game/Sessions/ZoneIn at the first
    /// ClientIsReady and at the end of every re-zone.
    /// </summary>
    [ZoneMessage(ZoneBase.ZoneDoneSendingInitialData, Direction.ToClient)]
    public sealed class ZoneDoneSendingInitialData : ZoneMessage
    {
        public override void Read(GamePacketReader reader) { }

        public override void Write(GamePacketWriter writer) { }
    }
}

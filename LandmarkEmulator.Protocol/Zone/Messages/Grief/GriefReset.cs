// GriefBase 0xC0 sub 3 (S→C): everything back to 0 (rewrite Phase 4 lane L9; written by hand in Game/Combat/Grief.cs
// before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GriefReset, 0xC0 sub 3, S→C, body empty [P]: points, damage points and level back to 0, which the client applies
    /// silently (Game/Combat/Grief.cs, the admin / dev reset).
    /// </summary>
    [ZoneMessage(ZoneBase.Grief, GriefSub.Reset, Direction.ToClient)]
    public sealed class GriefReset : ZoneMessage
    {
        public override void Read(GamePacketReader reader)
        {
        }

        public override void Write(GamePacketWriter writer)
        {
        }
    }
}

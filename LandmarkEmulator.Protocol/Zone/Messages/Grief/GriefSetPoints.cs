// GriefBase 0xC0 sub 1 (S→C): the grief points (rewrite Phase 4 lane L9; written by hand in Game/Combat/Grief.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GriefSetPoints (the client's SetGriefPoints), 0xC0 sub 1, S→C (handler 0.695 FUN_142ee1d80) [P]. Layout:
    /// <c>{i32 points, i32 damage points}</c>; a negative value keeps the stored one. The client prints "You have %d grief
    /// points." with the points it then holds, so both -1 is the check that the login block reached it
    /// (Game/Combat/Grief.cs: Show, admin and dev commands, the flush of new points).
    /// </summary>
    [ZoneMessage(ZoneBase.Grief, GriefSub.SetPoints, Direction.ToClient)]
    public sealed class GriefSetPoints : ZoneMessage
    {
        public int Points { get; set; }
        public int DamagePoints { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Points = reader.ReadI32();
            DamagePoints = reader.ReadI32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteI32(Points);
            writer.WriteI32(DamagePoints);
        }
    }
}

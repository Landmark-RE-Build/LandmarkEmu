// TargetBase 0xB5 sub 7 (S→C): the server confirms a cleared target slot (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Targeting.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TargetRemoveTarget (TargetPacketRemoveTarget), 0xB5 sub 7, S→C [P]. Layout: <c>{u32 slot, bool ok}</c>: the answer
    /// to <see cref="TargetRequestRemoveTarget"/>, which the client repeats until it comes (Game/Combat/Targeting.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Target, TargetSub.RemoveTarget, Direction.ToClient)]
    public sealed class TargetRemoveTarget : ZoneMessage
    {
        public uint Slot { get; set; }
        public bool Ok { get; set; } = true;

        public override void Read(GamePacketReader reader)
        {
            Slot = reader.ReadU32();
            Ok = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Slot);
            writer.WriteBool(Ok);
        }
    }
}

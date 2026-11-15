// TargetBase 0xB5 sub 6 (S→C): the server confirms a target slot (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Targeting.cs and Game/Production/Gathering.Health.cs, lane L5's site, before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// TargetSetTarget (TargetPacketSetTarget), 0xB5 sub 6, S→C (handler 0.695 FUN_14313c120) [P]. Layout:
    /// <c>{u64 target, u32 slot, bool ok}</c>. The client only adopts a target the server confirms (the handler needs the
    /// success flag), and adopts the slot the answer carries (FUN_1431e6b40), so a gathering node goes into the harvest
    /// slot 9 whatever slot was asked. Sent for a RequestSetTarget (Game/Combat/Targeting.cs) and by the gathering nodes
    /// (Game/Production/Gathering.Health.cs: the tree's health bar).
    /// </summary>
    [ZoneMessage(ZoneBase.Target, TargetSub.SetTarget, Direction.ToClient)]
    public sealed class TargetSetTarget : ZoneMessage
    {
        public ulong Target { get; set; }
        public uint Slot { get; set; }
        public bool Ok { get; set; } = true;

        public override void Read(GamePacketReader reader)
        {
            Target = reader.ReadU64();
            Slot = reader.ReadU32();
            Ok = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Target);
            writer.WriteU32(Slot);
            writer.WriteBool(Ok);
        }
    }
}

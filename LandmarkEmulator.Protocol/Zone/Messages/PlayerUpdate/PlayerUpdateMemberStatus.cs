// PlayerUpdate 0x26 sub 0x35 MemberStatus (S→C): another player's member flag (rewrite Phase 4 lane L4; the layout
// Game/Progression/Membership.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerUpdate 0x26 sub 0x35 MemberStatus, S→C [P: 0.695 dispatcher FUN_142cdfa60 case 0x34, reader FUN_142c4f210 →
    /// FUN_142c25ad0 (u16, u32 sub, u64 guid +0x18, bool +0x20; the packet must be consumed exactly)]. Layout:
    /// <c>{u64 entity guid, bool member}</c>. The client finds the entity (FUN_142f85390) and sets its member bit
    /// (FUN_142ec2ff0, effect flag 1: the effect id would come from the hash 0x782d2049, which the 0.695 data does not
    /// define, so nothing plays). Sent to the players in the landscape when a player's membership starts or ends, as
    /// they got the flag in AddLightweightPc when the player was introduced.
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.MemberStatus, Direction.ToClient)]
    public sealed class PlayerUpdateMemberStatus : ZoneMessage
    {
        public ulong Guid { get; set; }
        public bool Member { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Member = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteBool(Member);
        }
    }
}

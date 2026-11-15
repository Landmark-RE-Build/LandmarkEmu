// ClientMembershipActivation 0x66 (S→C, no sub): the account's membership type (rewrite Phase 4 lane L4; the layout
// Game/Progression/Membership.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketMembershipActivation, 0x66, S→C, no sub [P layout: 0.695 reader FUN_142c4a7c0 reads u16 + u32 and accepts
    /// the packet only when nothing is left]. Layout: <c>{u32 type}</c> (0 none, 1 member; the membership types of
    /// Game/Progression/Membership). The client stores the type, flags its own entity and refreshes its activity list.
    /// Sent when the type changes (a purchase, a trial key, the end of a membership, an admin change).
    /// </summary>
    [ZoneMessage(ZoneBase.ClientMembershipActivation, Direction.ToClient)]
    public sealed class ClientMembershipActivation : ZoneMessage
    {
        public uint Type { get; set; }

        public override void Read(GamePacketReader reader) => Type = reader.ReadU32();

        public override void Write(GamePacketWriter writer) => writer.WriteU32(Type);
    }
}

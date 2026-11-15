// LoginQueueStatus 0xE0 (S->C, no sub): a waiting player's place in the travel queue (rewrite Phase 4 lane L11;
// written by hand in Game/World/TravelQueue.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PacketLoginQueueStatus 0xE0, S→C, no sub (0.695 reader FUN_14316d6d0, handler FUN_143171ae0 → FUN_14368afa0 with
    /// state 2): fills the queue data source and, the first time, runs GameEvents:OnQueueShow(1), which opens
    /// LoginQueueDialog (LoginQueueDialog.swf: Type 2 shows "Ui.LocationFullQueueMessage", the place and the estimate).
    /// Layout, as the login tunnel's type 3 ([P], auth LoginQueue): <c>{u32 place (0-based, shown + 1), u32 members in
    /// queue, u32 non-members in queue, u32 member seconds per place, u32 non-member seconds per place, u8 is member, then
    /// four u32 the handler does not use}</c>. Sent to every player waiting for a full landscape (Game/World/TravelQueue,
    /// OPEN-LEADS L60).
    /// </summary>
    [ZoneMessage(ZoneBase.LoginQueueStatus, Direction.ToClient)]
    public sealed class LoginQueueStatus : ZoneMessage
    {
        /// <summary>The player's place, 0-based (members first in the line).</summary>
        public uint Place { get; set; }
        public uint MembersInQueue { get; set; }
        public uint NonMembersInQueue { get; set; }
        public uint MemberSecondsPerPlace { get; set; }
        public uint NonMemberSecondsPerPlace { get; set; }
        public bool IsMember { get; set; }
        /// <summary>The four u32 after the member flag [?: the client's handler does not read them]; sent 0.</summary>
        public uint Unknown0 { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Place = reader.ReadU32();
            MembersInQueue = reader.ReadU32();
            NonMembersInQueue = reader.ReadU32();
            MemberSecondsPerPlace = reader.ReadU32();
            NonMemberSecondsPerPlace = reader.ReadU32();
            IsMember = reader.ReadBool();
            Unknown0 = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            Unknown3 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Place);
            writer.WriteU32(MembersInQueue);
            writer.WriteU32(NonMembersInQueue);
            writer.WriteU32(MemberSecondsPerPlace);
            writer.WriteU32(NonMemberSecondsPerPlace);
            writer.WriteBool(IsMember);
            writer.WriteU32(Unknown0);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteU32(Unknown3);
        }
    }
}

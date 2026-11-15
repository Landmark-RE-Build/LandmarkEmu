// GroupsBase 0x2B sub 8 (S→C): the crown moves (rewrite Phase 4, lane L1a; the layout the world and the social service wrote
// by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketSetGroupOwner, 0x2B sub 8, S→C (0.589 reader FUN_142d46230, and the 0.695 client's) [P]. Layout:
    /// <c>{u32 state, u32 reason, u64 new leader, u32}</c>; states 1 request, 2 applied (the client moves the crown in its
    /// current group), 3 error (with the reason). The server sends only state 2 (<see cref="Applied"/>).
    /// <see cref="Unknown0"/> is sent as 0 (meaning open).
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.SetGroupOwner, Direction.ToClient)]
    public sealed class GroupSetGroupOwner : ZoneMessage
    {
        public const uint StateRequest = 1, StateApplied = 2, StateError = 3;

        public uint State { get; set; }
        public uint Reason { get; set; }
        public ulong NewLeader { get; set; }
        public uint Unknown0 { get; set; }

        /// <summary>State 2 "applied": the crown goes to the new leader.</summary>
        public static GroupSetGroupOwner Applied(ulong newLeader) => new() { State = StateApplied, NewLeader = newLeader };

        public override void Read(GamePacketReader reader)
        {
            State = reader.ReadU32();
            Reason = reader.ReadU32();
            NewLeader = reader.ReadU64();
            Unknown0 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(State);
            writer.WriteU32(Reason);
            writer.WriteU64(NewLeader);
            writer.WriteU32(Unknown0);
        }
    }
}

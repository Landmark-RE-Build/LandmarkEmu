// GroupsBase 0x2B sub 0x24 (S→C): the Chaos Cavern group trip's offer (rewrite Phase 4, lane L1a; the layout the
// world's Game/Social/Groups.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketInviteToGroupContent, 0x2B sub 0x24, S→C (0.695 reader FUN_142ddd7c0, handler FUN_142debfa0;
    /// and the 0.589 client's reader) [P]. Layout: <c>{u32, u64 inviter, 6 × u32, f32}</c>. When the inviter is in its group
    /// the client asks "[*player*] is venturing into the Chaos Caverns for an epic adventure. Are you brave enough to join
    /// them?" (GAQ.GroupMemberContent, 574353); Yes answers with <see cref="GroupAcceptTeleport"/>. The dialog reads only
    /// the inviter: the server sends 2, then 0 × 6 and 1.0 (<see cref="Unknown0"/> .. <see cref="Unknown7"/>, inferred;
    /// meaning open).
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.InviteToGroupContent, Direction.ToClient)]
    public sealed class GroupInviteToGroupContent : ZoneMessage
    {
        public uint Unknown0 { get; set; }
        public ulong Inviter { get; set; }
        public uint Unknown1 { get; set; }
        public uint Unknown2 { get; set; }
        public uint Unknown3 { get; set; }
        public uint Unknown4 { get; set; }
        public uint Unknown5 { get; set; }
        public uint Unknown6 { get; set; }
        public float Unknown7 { get; set; }

        /// <summary>The offer the world sends: the values above.</summary>
        public static GroupInviteToGroupContent Of(ulong inviter) => new() { Unknown0 = 2, Inviter = inviter, Unknown7 = 1f };

        public override void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadU32();
            Inviter = reader.ReadU64();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadU32();
            Unknown3 = reader.ReadU32();
            Unknown4 = reader.ReadU32();
            Unknown5 = reader.ReadU32();
            Unknown6 = reader.ReadU32();
            Unknown7 = reader.ReadF32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Unknown0);
            writer.WriteU64(Inviter);
            writer.WriteU32(Unknown1);
            writer.WriteU32(Unknown2);
            writer.WriteU32(Unknown3);
            writer.WriteU32(Unknown4);
            writer.WriteU32(Unknown5);
            writer.WriteU32(Unknown6);
            writer.WriteF32(Unknown7);
        }
    }
}

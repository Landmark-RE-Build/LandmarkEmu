// GroupsBase 0x2B sub 1 (C→S): an invitation (rewrite Phase 4, lane L1a; the world's Game/Social/Groups.cs and the social
// service read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Groups::GroupPacketInvite as the client sends it, 0x2B sub 1, C→S (the 0.695 and 0.589
    /// clients' writers) [P]. Layout: <c>{u32 type, u32 code, u32, u64 key, u32 raid flag, GroupPlayer inviter, GroupPlayer
    /// invitee, tail}</c>: the client's own invite record without its last u32, which the server never read
    /// (<see cref="Tail"/>, with anything after it). "/invite Name" ("/party invite Name") names the invitee
    /// (<see cref="Invitee"/>'s first name, trimmed by the server); the right-click menu (Groups.GroupInviteByGuid) gives
    /// only its guid. A body too short for these fields does not read and the dispatcher drops it. Handled where the
    /// groups live: the world in process (Game/Social/Groups.cs), else the social service (the bytes the client sent,
    /// <see cref="ZoneMessage.Source"/>), which answers with <see cref="GroupInvite"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.Groups, GroupsSub.Invite, Direction.ToServer)]
    public sealed class GroupInviteRequest : ZoneMessage
    {
        public uint Type { get; set; }
        public uint Code { get; set; }
        public uint Unknown0 { get; set; }
        public ulong Key { get; set; }
        public uint Raid { get; set; }
        public GroupPlayer Inviter { get; set; } = new();
        public GroupPlayer Invitee { get; set; } = new();
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Type = reader.ReadU32();
            Code = reader.ReadU32();
            Unknown0 = reader.ReadU32();
            Key = reader.ReadU64();
            Raid = reader.ReadU32();
            Inviter = reader.ReadRecord<GroupPlayer>();
            Invitee = reader.ReadRecord<GroupPlayer>();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Type);
            writer.WriteU32(Code);
            writer.WriteU32(Unknown0);
            writer.WriteU64(Key);
            writer.WriteU32(Raid);
            writer.WriteRecord(Inviter);
            writer.WriteRecord(Invitee);
            writer.WriteBytes(Tail);
        }
    }
}

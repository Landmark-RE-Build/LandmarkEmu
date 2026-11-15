// FriendBase 0x4D sub 2 (S→C): a friend came online (rewrite Phase 4, lane L1a).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FriendOnlinePacket, 0x4D sub 2, S→C (the 0.695 and 0.589 clients' readers; handler 0.589
    /// FUN_143493150) [P]. Layout: <c>{str name, u64 guid, bool}</c>. Sent only to the players who list the one who came
    /// online. The bool's meaning is open (the server always sends true, <see cref="Unknown0"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Friend, FriendSub.Online, Direction.ToClient)]
    public sealed class FriendOnline : ZoneMessage
    {
        public string Name { get; set; } = "";
        public ulong Guid { get; set; }
        public bool Unknown0 { get; set; } = true;

        public override void Read(GamePacketReader reader)
        {
            Name = reader.ReadStr();
            Guid = reader.ReadU64();
            Unknown0 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Name);
            writer.WriteU64(Guid);
            writer.WriteBool(Unknown0);
        }
    }
}

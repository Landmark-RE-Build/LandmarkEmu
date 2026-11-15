// FriendBase 0x4D sub 0x0B (C→S): the friends window's report on world entry (rewrite Phase 4, lane L1a).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FriendUpdateExtraInfos, 0x4D sub 0x0B, C→S (the 0.695 and 0.589 clients' writers) [P: seen on world
    /// entry as <c>{u32 1, str, str, str}</c>, the friends window's settings]. The server only logs it and answers
    /// nothing, so the whole body is kept undecoded as <see cref="Tail"/> (any body reads, as before); the fields'
    /// meaning is open (OPEN-LEADS).
    /// </summary>
    [ZoneMessage(ZoneBase.Friend, FriendSub.UpdateExtraInfos, Direction.ToServer)]
    public sealed class FriendUpdateExtraInfos : ZoneMessage
    {
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

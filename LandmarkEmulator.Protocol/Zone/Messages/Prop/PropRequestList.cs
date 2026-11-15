// PropBase 0xED sub 9 (C→S): the /queryprops developer query (Phase 4 lane L3; logged in Network/Handlers/PropHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RequestList (PropPacketRequestList), PropBase 0xED sub 9 (u8), C→S (/queryprops: CommandQueryProps FUN_1433a22d0 → FUN_1433b2480, no admin check; the prop manager's own sender FUN_142fc0320 has no reference) [P]. Layout: <c>{str query}</c>, kept whole in <see cref="Tail"/>: the server only logs it. A developer query with no live answer found: the ListReply 0xED / 0xA (reader FUN_142faa9b0) went out at zone-in (L52) [I]; no reply (agent-l140.md B4).
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.RequestList, Direction.ToServer)]
    public sealed class PropRequestList : ZoneMessage
    {
        /// <summary>The whole body (the query string with its u32 length), logged as hex.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

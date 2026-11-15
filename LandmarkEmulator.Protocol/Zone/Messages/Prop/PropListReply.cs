// PropBase 0xED sub 0x0A (S→C): the prop definition list the zone-in sends (Phase 4 core-unblock; the orchestrator's
// decision: the model carries the body built once, so the 354 KB list is not written again for every zone-in).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ListReply (PropPacketListReply), PropBase 0xED sub 0x0A (u8), S→C (0.695 reader FUN_142faa9b0, the PropBase
    /// dispatcher's case 10; 0.589 FUN_142f0bc80) [P]. The body after the sub is the <see cref="Records.PropBaseList"/>
    /// record (u64 player, the reply status, u32 n = 1982 prop entries; the definition codecs' record, about 354 KB).
    /// <para>The model carries the record's bytes as they were built once from the prop-base definitions
    /// (<see cref="Body"/>; the world: <c>Defs.PropBaseBody</c>, through one packet made per definition snapshot in
    /// <c>Game/Sessions/ZoneIn</c>), not the decoded record: decode them with <see cref="Records.PropBaseList"/> when the
    /// entries are needed. Read keeps the bytes the same way, so the parser and the round trip see the same body.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.ListReply, Direction.ToClient)]
    public sealed class PropListReply : ZoneMessage
    {
        /// <summary>The <see cref="Records.PropBaseList"/> record's bytes (everything after the sub byte).</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        /// <summary>
        /// The model of a body built with its sub byte first (DefinitionPackets.PropBaseList: <c>0A</c>, then the record),
        /// as the zone-in sent it before; the bytes after the sub become <see cref="Body"/>.
        /// </summary>
        public static PropListReply OfBodyWithSub(byte[] subAndBody)
        {
            if (subAndBody is not { Length: > 0 } || subAndBody[0] != PropSub.ListReply)
                throw new ArgumentException("a PropBase ListReply body starts with its sub byte 0x0A", nameof(subAndBody));
            return new PropListReply { Body = subAndBody[1..] };
        }

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}

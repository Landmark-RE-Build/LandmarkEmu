// ActivityManager 0x8F sub 1 (S→C): the profile activity list (rewrite Phase 4 lane L12; written by hand as a captured
// hex body in Game/Sessions/ZoneIn before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ActivityManagerBasePacket ProfileActivityList, family 0x8F sub 1 (u8), S→C (the client's ActivityProfileListPacket,
    /// read by the 0.695 and 0.589 clients) [P class; layout not decoded]. An empty list, as live sent it
    /// (docs/unknowns.md): the four bytes after the sub are kept whole in <see cref="Tail"/> until the reader's fields are
    /// named (OPEN-LEADS). Sent once by Game/Sessions/ZoneIn at the first ClientIsReady (<see cref="Live"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.ActivityManager, ActivityManagerSub.ProfileActivityList, Direction.ToClient)]
    public sealed class ActivityManagerProfileActivityList : ZoneMessage
    {
        /// <summary>[?] the body after the sub (fields not decoded): <c>00 00 00 00</c> from the server.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The empty list live sent.</summary>
        public static ActivityManagerProfileActivityList Live() => new() { Tail = new byte[4] };

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

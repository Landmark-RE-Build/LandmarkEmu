// Activity 0xA0 sub 1 (S→C): the activity list at zone-in and on a refresh (rewrite Phase 4 lane L12; a captured hex
// body in Game/Sessions/ZoneIn and Network/Handlers/ActivityHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ActivityPacketListOfActivities, family 0xA0 sub 1 (u8), S→C (the 0.695 and 0.589 clients' readers) [P
    /// class; layout not decoded]. The live capture's empty list: the nine bytes after the sub (<c>01 02 00 00 00 00 00 00
    /// 00</c>, the kind byte first) are kept whole in <see cref="Tail"/> until the fields are named (OPEN-LEADS). Sent by
    /// Game/Sessions/ZoneIn at the first ClientIsReady and by Network/Handlers/ActivityHandler for a list refresh
    /// (<see cref="Live"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Activity, ActivitySub.Activity, Direction.ToClient)]
    public sealed class ActivityListOfActivities : ZoneMessage
    {
        /// <summary>[?] the body after the sub (fields not decoded).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The empty list live sent.</summary>
        public static ActivityListOfActivities Live() => new() { Tail = new byte[] { 0x01, 0x02, 0, 0, 0, 0, 0, 0, 0 } };

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

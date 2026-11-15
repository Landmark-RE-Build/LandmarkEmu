// ActionManager 0x9A sub 4 (C→S): put every hotbar slot back to its default (rewrite Phase 4 lane L5).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ActionManagerPacketDefaultAllSlots, ActionManager 0x9A sub 4, C→S (client FUN_14339f180) [P]. Layout: <c>{}</c>.
    /// The client has already put every slot back to its ActionSlotDefinitions default; the server forgets every saved
    /// choice (Player.ForgetActionSlots). Nothing is sent. Any body is accepted, as before.
    /// </summary>
    [ZoneMessage(ZoneBase.ActionManager, ActionManagerSub.DefaultAllSlots, Direction.ToServer)]
    public sealed class ActionManagerDefaultAllSlots : ZoneMessage
    {
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

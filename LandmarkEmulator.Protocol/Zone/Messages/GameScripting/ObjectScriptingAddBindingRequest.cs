// GameScripting 0x111 sub 0x10 (C→S): add a Link (rewrite Phase 4 lane L6; the read Game/Games/StoryTools.Handle did by
// hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketAddBindingRequest, 0x111 sub 0x10, C→S [P]. Layout: <c>{u64 source, u64 target, u32 event,
    /// u32 action}</c>: when the source prop's event fires, run the target prop's action. The client's add request
    /// carries no values for the binding's two fixed arrays (see <see cref="ObjectScriptingBinding"/>). Strict: a body
    /// shorter than 24 bytes is dropped (the old reader threw on it); bytes after it are <see cref="Tail"/>. Answered with
    /// <see cref="ObjectScriptingAddBindingResponse"/> (sub 5); counts against the player's storage limit.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.AddBindingRequest, Direction.ToServer)]
    public sealed class ObjectScriptingAddBindingRequest : ZoneMessage
    {
        public ulong SourceProp { get; set; }
        public ulong TargetProp { get; set; }
        public uint EventId { get; set; }
        public uint ActionId { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            SourceProp = reader.ReadU64();
            TargetProp = reader.ReadU64();
            EventId = reader.ReadU32();
            ActionId = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(SourceProp);
            writer.WriteU64(TargetProp);
            writer.WriteU32(EventId);
            writer.WriteU32(ActionId);
            writer.WriteBytes(Tail);
        }
    }
}

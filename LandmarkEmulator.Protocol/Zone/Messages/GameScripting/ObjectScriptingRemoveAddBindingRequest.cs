// GameScripting 0x111 sub 0x16 (C→S): replace a Link (rewrite Phase 4 lane L6; the read Game/Games/StoryTools.Handle did
// by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketRemoveAddBindingRequest, 0x111 sub 0x16, C→S [P]. Layout: <c>{u64 link, u64 source, u64
    /// target, u32 event, u32 action}</c>: the Link to replace and the new one. Strict: a body shorter than 32 bytes is
    /// dropped (the old reader threw on it); bytes after it are <see cref="Tail"/>. Answered with
    /// <see cref="ObjectScriptingRemoveAddBindingResponse"/> (sub 11); counts against the player's storage limit.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.RemoveAddBindingRequest, Direction.ToServer)]
    public sealed class ObjectScriptingRemoveAddBindingRequest : ZoneMessage
    {
        public ulong LinkId { get; set; }
        public ulong SourceProp { get; set; }
        public ulong TargetProp { get; set; }
        public uint EventId { get; set; }
        public uint ActionId { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            LinkId = reader.ReadU64();
            SourceProp = reader.ReadU64();
            TargetProp = reader.ReadU64();
            EventId = reader.ReadU32();
            ActionId = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(LinkId);
            writer.WriteU64(SourceProp);
            writer.WriteU64(TargetProp);
            writer.WriteU32(EventId);
            writer.WriteU32(ActionId);
            writer.WriteBytes(Tail);
        }
    }
}

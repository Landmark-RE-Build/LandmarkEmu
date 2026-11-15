// GameScripting 0x111 sub 0x12 (C→S): remove one Link (rewrite Phase 4 lane L6; the read Game/Games/StoryTools.Handle
// did by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketRemoveBindingRequest, 0x111 sub 0x12, C→S [P]. Layout: <c>{u64 link}</c> (the id from
    /// <see cref="ObjectScriptingBinding.Id"/>). Strict: a body shorter than 8 bytes is dropped (the old reader threw on
    /// it); bytes after it are <see cref="Tail"/>. Answered with <see cref="ObjectScriptingRemoveBindingResponse"/>
    /// (sub 7); counts against the player's storage limit.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.RemoveBindingRequest, Direction.ToServer)]
    public sealed class ObjectScriptingRemoveBindingRequest : ZoneMessage
    {
        public ulong LinkId { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            LinkId = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(LinkId);
            writer.WriteBytes(Tail);
        }
    }
}

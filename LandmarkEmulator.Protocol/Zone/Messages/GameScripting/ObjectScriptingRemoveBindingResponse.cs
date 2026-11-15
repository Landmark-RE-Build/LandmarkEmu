// GameScripting 0x111 sub 7 (S→C): the answer to RemoveBinding (rewrite Phase 4 lane L6; the layout
// Game/Games/StoryTools.Handle wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketRemoveBindingResponse, 0x111 sub 7, S→C [P]. Layout: <c>{u64 link, u32 result}</c> (0 =
    /// removed, 1 = failed). The answer to <see cref="ObjectScriptingRemoveBindingRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.RemoveBindingResponse, Direction.ToClient)]
    public sealed class ObjectScriptingRemoveBindingResponse : ZoneMessage
    {
        public ulong LinkId { get; set; }
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader)
        {
            LinkId = reader.ReadU64();
            Result = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(LinkId);
            writer.WriteU32(Result);
        }
    }
}

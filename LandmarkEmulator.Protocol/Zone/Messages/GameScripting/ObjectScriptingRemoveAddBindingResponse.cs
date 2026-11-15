// GameScripting 0x111 sub 11 (S→C): the answer to RemoveAddBinding (rewrite Phase 4 lane L6; the layout
// Game/Games/StoryTools.Handle wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketRemoveAddBindingResponse, 0x111 sub 11, S→C [P]. Layout: <c>{u64 link, u64 source, u64
    /// target, u32 event, u32 action, u32 result}</c>: the request's fields and the result. The client (FUN_142fef9b0)
    /// keeps showing the old Link when the result is not 0. The answer to
    /// <see cref="ObjectScriptingRemoveAddBindingRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.RemoveAddBindingResponse, Direction.ToClient)]
    public sealed class ObjectScriptingRemoveAddBindingResponse : ZoneMessage
    {
        public ulong LinkId { get; set; }
        public ulong SourceProp { get; set; }
        public ulong TargetProp { get; set; }
        public uint EventId { get; set; }
        public uint ActionId { get; set; }
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader)
        {
            LinkId = reader.ReadU64();
            SourceProp = reader.ReadU64();
            TargetProp = reader.ReadU64();
            EventId = reader.ReadU32();
            ActionId = reader.ReadU32();
            Result = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(LinkId);
            writer.WriteU64(SourceProp);
            writer.WriteU64(TargetProp);
            writer.WriteU32(EventId);
            writer.WriteU32(ActionId);
            writer.WriteU32(Result);
        }
    }
}

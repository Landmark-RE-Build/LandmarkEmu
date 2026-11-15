// GameScripting 0x111 sub 5 (S→C): the answer to AddBinding (rewrite Phase 4 lane L6; the layout
// Game/Games/StoryTools.Handle wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketAddBindingResponse, 0x111 sub 5, S→C [P]. Layout: <c>{u64 source, u64 target, u32 event, u32
    /// action, u32 result}</c>: the request's Link and the result (0 = added, 1 = failed, 3 = a duplicate, 4 = the event
    /// takes a single Link). The answer to <see cref="ObjectScriptingAddBindingRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.AddBindingResponse, Direction.ToClient)]
    public sealed class ObjectScriptingAddBindingResponse : ZoneMessage
    {
        public ulong SourceProp { get; set; }
        public ulong TargetProp { get; set; }
        public uint EventId { get; set; }
        public uint ActionId { get; set; }
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader)
        {
            SourceProp = reader.ReadU64();
            TargetProp = reader.ReadU64();
            EventId = reader.ReadU32();
            ActionId = reader.ReadU32();
            Result = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(SourceProp);
            writer.WriteU64(TargetProp);
            writer.WriteU32(EventId);
            writer.WriteU32(ActionId);
            writer.WriteU32(Result);
        }
    }
}

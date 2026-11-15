// GameScripting 0x111 sub 6 (S→C): a prop's Links (rewrite Phase 4 lane L6; the layout Game/Games/StoryTools.SendLinks
// wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketListBindingsResponse, 0x111 sub 6, S→C [P]. Layout: <c>{u64 prop, u32 result, u32 n ×
    /// <see cref="ObjectScriptingBinding"/>}</c>: the Links the prop is the source or the target of. The answer to
    /// <see cref="ObjectScriptingListBindingsRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.ListBindingsResponse, Direction.ToClient)]
    public sealed class ObjectScriptingListBindingsResponse : ZoneMessage
    {
        public ulong Prop { get; set; }
        public uint Result { get; set; }
        public List<ObjectScriptingBinding> Bindings { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Prop = reader.ReadU64();
            Result = reader.ReadU32();
            Bindings = reader.ReadRecords<ObjectScriptingBinding>(ObjectScriptingBinding.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Prop);
            writer.WriteU32(Result);
            writer.WriteRecords(Bindings);
        }
    }
}

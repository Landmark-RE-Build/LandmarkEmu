// GameScripting 0x111 sub 3 (S→C): the actions a prop offers (rewrite Phase 4 lane L6; the layout
// Game/Games/StoryTools.Handle wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketSupportedActionsResponse, 0x111 sub 3, S→C [P]. Layout: <c>{u64 prop, u32 result, u32 n ×
    /// <see cref="ObjectScriptingDefinition"/>}</c>; result 1 for a prop without a Link kind. The answer to
    /// <see cref="ObjectScriptingSupportedActionsRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.SupportedActionsResponse, Direction.ToClient)]
    public sealed class ObjectScriptingSupportedActionsResponse : ZoneMessage
    {
        public ulong Prop { get; set; }
        public uint Result { get; set; }
        public List<ObjectScriptingDefinition> Definitions { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Prop = reader.ReadU64();
            Result = reader.ReadU32();
            Definitions = reader.ReadRecords<ObjectScriptingDefinition>(ObjectScriptingDefinition.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Prop);
            writer.WriteU32(Result);
            writer.WriteRecords(Definitions);
        }
    }
}

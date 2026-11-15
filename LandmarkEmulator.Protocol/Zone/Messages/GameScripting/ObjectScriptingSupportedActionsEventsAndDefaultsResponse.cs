// GameScripting 0x111 sub 4 (S→C): a prop's actions, events and default Links (rewrite Phase 4 lane L6; the layout
// Game/Games/StoryTools.Handle wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketSupportedActionsEventsAndDefaultsResponse, 0x111 sub 4, S→C [P]. Layout: <c>{u64 prop, u32
    /// result, u32 n × <see cref="ObjectScriptingDefinition"/> actions, u32 n × <see cref="ObjectScriptingDefinition"/>
    /// events, u32 n default links}</c>. The server has no default Links and always sends 0 for their count; the layout
    /// of a default link entry is not known, so anything after the count is <see cref="Tail"/>. The answer to
    /// <see cref="ObjectScriptingSupportedActionsEventsAndDefaultsRequest"/>, the Links window of the prop menu.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.SupportedActionsEventsAndDefaultsResponse, Direction.ToClient)]
    public sealed class ObjectScriptingSupportedActionsEventsAndDefaultsResponse : ZoneMessage
    {
        public ulong Prop { get; set; }
        public uint Result { get; set; }
        public List<ObjectScriptingDefinition> Actions { get; set; } = new();
        public List<ObjectScriptingDefinition> Events { get; set; } = new();
        /// <summary>The count of default Links (0 from the server).</summary>
        public uint DefaultCount { get; set; }
        /// <summary>The default Links' entries, not decoded (the server sends none).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Prop = reader.ReadU64();
            Result = reader.ReadU32();
            Actions = reader.ReadRecords<ObjectScriptingDefinition>(ObjectScriptingDefinition.MinimumSize);
            Events = reader.ReadRecords<ObjectScriptingDefinition>(ObjectScriptingDefinition.MinimumSize);
            DefaultCount = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Prop);
            writer.WriteU32(Result);
            writer.WriteRecords(Actions);
            writer.WriteRecords(Events);
            writer.WriteU32(DefaultCount);
            writer.WriteBytes(Tail);
        }
    }
}

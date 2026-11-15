// GameScripting 0x111: one event or action definition of the ObjectScripting replies (rewrite Phase 4 lane L6; the layout
// Game/Games/StoryTools.WriteDefinitions wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// An event or action a prop offers in Links. Layout (<see cref="MinimumSize"/> bytes): <c>{u32 id, u32 text id, u32
    /// sort order}</c>. The server's ids are the text ids, sorted in its own order (<see cref="Of"/>).
    /// </summary>
    public sealed class ObjectScriptingDefinition : IZoneRecord
    {
        public const uint MinimumSize = 12;

        public uint Id { get; set; }
        public uint TextId { get; set; }
        public uint SortOrder { get; set; }

        /// <summary>The server's list: each id is its own text id, sorted by its place (a null list is empty).</summary>
        public static List<ObjectScriptingDefinition> Of(uint[] ids)
        {
            ids ??= Array.Empty<uint>();
            var list = new List<ObjectScriptingDefinition>(ids.Length);
            for (int i = 0; i < ids.Length; i++)
                list.Add(new ObjectScriptingDefinition { Id = ids[i], TextId = ids[i], SortOrder = (uint)i });
            return list;
        }

        public void Read(GamePacketReader reader)
        {
            Id = reader.ReadU32();
            TextId = reader.ReadU32();
            SortOrder = reader.ReadU32();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Id);
            writer.WriteU32(TextId);
            writer.WriteU32(SortOrder);
        }
    }
}

// GameScripting 0x111 sub 1 (S→C): the props the player may link (rewrite Phase 4 lane L6; the layout
// Game/Games/StoryTools.SendSupportedObjects wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketSupportedObjectsResponse, 0x111 sub 1, S→C [P]. Layout: <c>{u32 result, u32 n × u64 prop}</c>:
    /// the linkable props on build sites the player can edit, on their landscape (every prop can be a Link's source
    /// since P6432, its click event). The answer to <see cref="ObjectScriptingSupportedObjectsRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.SupportedObjectsResponse, Direction.ToClient)]
    public sealed class ObjectScriptingSupportedObjectsResponse : ZoneMessage
    {
        public uint Result { get; set; }
        public List<ulong> Props { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Result = reader.ReadU32();
            Props = reader.ReadList(r => r.ReadU64(), 8);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Result);
            writer.WriteList(Props, (w, guid) => w.WriteU64(guid));
        }
    }
}

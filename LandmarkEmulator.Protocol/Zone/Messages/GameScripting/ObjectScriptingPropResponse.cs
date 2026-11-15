// GameScripting 0x111: the body several ObjectScripting replies share, {u64 prop, u32 result} (rewrite Phase 4 lane L6;
// the layout Game/Games/StoryTools.Handle wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// An ObjectScripting reply about one placed prop. Layout: <c>{u64 prop, u32 result}</c>; result 0 = done, 1 =
    /// failed (refused, or the prop unknown).
    /// </summary>
    public abstract class ObjectScriptingPropResponse : ZoneMessage
    {
        public ulong Prop { get; set; }
        public uint Result { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Prop = reader.ReadU64();
            Result = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Prop);
            writer.WriteU32(Result);
        }
    }
}

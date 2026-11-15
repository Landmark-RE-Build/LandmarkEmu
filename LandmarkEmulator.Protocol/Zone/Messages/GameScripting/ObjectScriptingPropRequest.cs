// GameScripting 0x111: the body several ObjectScripting requests share, {u64 prop} (rewrite Phase 4 lane L6; the reads
// Game/Games/StoryTools.Handle did by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// An ObjectScripting request about one placed prop. Layout: <c>{u64 prop}</c>. Strict for the prop guid: a body
    /// shorter than 8 bytes is dropped (the old reader threw on it); bytes after it are <see cref="Tail"/>, which the
    /// server never read.
    /// </summary>
    public abstract class ObjectScriptingPropRequest : ZoneMessage
    {
        /// <summary>The placed prop's guid.</summary>
        public ulong Prop { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Prop = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Prop);
            writer.WriteBytes(Tail);
        }
    }
}

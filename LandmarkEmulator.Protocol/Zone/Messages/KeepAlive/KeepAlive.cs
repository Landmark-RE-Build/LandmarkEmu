// KeepAlive 0x63 (C→S, no sub): the client's periodic keep-alive. On its new-form model since rewrite step W3.8 (the
// per-family recipe in docs/packets/recipe.md; a legacy IReadable / IWritable model before, which core tests used as
// their legacy example).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// KeepAlive (0x63, C→S) {u32 game time}: sent periodically. No reply; any packet keeps the session alive. The game
    /// time is the client's synced clock FUN_142cd2690 (ms) [P]; the server keeps it (WorldSession.ClientClockNow) for
    /// packets that carry a start time on that clock (InstancedGame PropInteraction).
    /// <para>Strict, as the server always read it: a body shorter than the u32 throws (the dispatcher drops it with a
    /// warning); bytes after it are left unread (the dispatcher's trailing-bytes warning).</para>
    /// </summary>
    [ZoneMessage(ZoneBase.KeepAlive, Direction.ToServer)]
    public sealed class KeepAlive : ZoneMessage
    {
        public uint GameTime { get; set; }

        public override void Read(GamePacketReader reader) => GameTime = reader.ReadU32();

        public override void Write(GamePacketWriter writer) => writer.WriteU32(GameTime);
    }
}

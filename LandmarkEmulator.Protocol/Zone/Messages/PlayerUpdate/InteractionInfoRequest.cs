// PlayerUpdate 0x26 sub 0x69 (C→S): InteractionInfoRequest (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; a legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InteractionInfoRequest, PlayerUpdate 0x26 sub 0x69, C→S: the client asks how it can interact with flagged entities
    /// (sent again every few seconds while they are near); answered by Game.Fixtures.Props.SendInteractionInfo. Layout:
    /// <c>{u32 n, n × u64 guid}</c>.
    /// <para>Read as the server always read it: the count is strict (an empty body throws); the list stops where no
    /// whole guid is left (<see cref="ZoneMessage.Truncated"/> when it holds fewer than the count; the count is kept for
    /// Write). Bytes after the list are not read and keep the dispatcher's trailing-bytes warning.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.InteractionInfoRequest, Direction.ToServer)]
    public sealed class InteractionInfoRequest : ZoneMessage
    {
        /// <summary>The count the body gave (written back by Write; the list may hold fewer).</summary>
        private uint count;

        public List<ulong> Guids { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            count = reader.ReadU32();
            for (uint i = 0; i < count && reader.BytesRemaining >= 8; i++)
                Guids.Add(reader.ReadU64());
            Truncated = Guids.Count < count;
        }

        public override void Write(GamePacketWriter writer)
        {
            // A short list: the count as read, then the guids Read found (docs/packets/recipe.md "Strict or lenient").
            writer.WriteU32(Truncated ? count : (uint)Guids.Count);
            foreach (ulong guid in Guids)
                writer.WriteU64(guid);
        }
    }
}

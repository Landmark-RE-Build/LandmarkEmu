// TemplateBase 0xF0: the requests that carry one u64 the server reads, then bytes it does not (rewrite Phase 4 lane L7;
// Game/Construction/Templates.cs read them by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A request of <c>{u64 guid, ...}</c> of which the server reads only the guid (<see cref="TemplateInstanceDetailsRequest"/>,
    /// <see cref="TemplateExportToItemRequest"/>, <see cref="TemplateMaterialsDataRequest"/>).
    /// <para>Lenient, as the server always read them: a body shorter than the u64 reads with
    /// <see cref="ZoneMessage.Truncated"/> set and no field (the server only counts and logs it); the bytes after the guid
    /// are <see cref="Tail"/>.</para>
    /// </summary>
    public abstract class TemplateGuidRequest : ZoneMessage
    {
        public ulong Guid { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 8)
                Truncated = true;
            else
                Guid = reader.ReadU64();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail (the mirror of Read on a short body, docs/packets/recipe.md).
            if (!Truncated)
                writer.WriteU64(Guid);
            writer.WriteBytes(Tail);
        }
    }
}

// A new-form model whose family header carries a sequence number (HeaderExtra.Sequence: ResourcesBase 0xC4); rewrite
// Phase 4 core step 3, docs/packets/recipe.md "Sending".
namespace LandmarkEmulator.Protocol.Zone
{
    /// <summary>
    /// A new-form model of a family whose header has a u32 sequence between the base and the sub
    /// (<see cref="HeaderExtra.Sequence"/>; Resources 0xC4, docs/protocol.md 1.3). <see cref="ZonePacket.Of"/> writes
    /// <see cref="Sequence"/> into the header (a model without this interface gets 0, as before), and the dispatcher sets
    /// it from the header of a packet it reads. It is no part of the body: <c>Read</c> and <c>Write</c> never touch it.
    /// </summary>
    public interface IZoneSequenced
    {
        /// <summary>The header's sequence number.</summary>
        uint Sequence { get; set; }
    }
}

// Recipe 0x42 sub 0x1C (C→S): ask for the component image sets (rewrite Phase 4 lane L5; written by hand in CraftingHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipecComponentImageSetIdsRequestPacket (the client's class name has the extra "c"), Recipe 0x42 sub 0x1C,
    /// C→S (built by the 0.695 client) [P: 67× in play]. No fields. Answered by
    /// <see cref="RecipeComponentImageSetIdsResponse"/> (an empty list for now).
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.ComponentImageSetIdsRequest, Direction.ToServer)]
    public sealed class RecipeComponentImageSetIdsRequest : ZoneMessage
    {
        /// <summary>Bytes the server never read (kept, so a longer body reads without a warning, as before).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Tail = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Tail);
    }
}

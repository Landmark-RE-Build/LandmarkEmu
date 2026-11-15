// Recipe 0x42 sub 0x1D (S→C): the component image sets (rewrite Phase 4 lane L5; written by hand in CraftingHandler before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Crafting::RecipecComponentImageSetIdsResponsePacket, Recipe 0x42 sub 0x1D, S→C (the 0.695 client's reader) [P: 67× in
    /// play]. Layout: <c>{u32 n × u32 image set id}</c> (a HashList&lt;int&gt;; the client stores it at its recipe manager
    /// +0x398). The answer to <see cref="RecipeComponentImageSetIdsRequest"/>; the server sends an empty list for now.
    /// </summary>
    [ZoneMessage(ZoneBase.Recipe, RecipeSub.ComponentImageSetIdsResponse, Direction.ToClient)]
    public sealed class RecipeComponentImageSetIdsResponse : ZoneMessage
    {
        /// <summary>The image set ids.</summary>
        public List<uint> ImageSetIds { get; set; } = new();

        public override void Read(GamePacketReader reader) => ImageSetIds = reader.ReadList(r => r.ReadU32(), 4);

        public override void Write(GamePacketWriter writer) => writer.WriteList(ImageSetIds, (w, id) => w.WriteU32(id));
    }
}

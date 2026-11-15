// MarketplaceImageBase 0x107: the sub-opcodes, written by hand next to the messages (the client's packet-id tables do
// not list the family, so tools/refactor/zone_subs.py generates none; docs/packets/recipe.md "Before you start").
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>The sub-opcodes of MarketplaceImageBase 0x107 (u16); the client sends only UploadRequest.</summary>
    public static class MarketplaceImageSub
    {
        /// <summary>C→S <see cref="MarketplaceImageUploadRequest"/>.</summary>
        public const uint UploadRequest = 1;
    }
}

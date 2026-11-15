// Fotomat 0x98 sub constants (rewrite Phase 5 wave D1, lane L8): the generated sub tables (Protocol/Zone/Subs/) have no
// Fotomat class, so its subs are written by hand next to its messages (docs/packets/recipe.md "Before you start").
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// FotomatBase 0x98 subs. The client reads and writes an i16 sub; the family is declared u8, so these are the sub's
    /// low byte and every model of the family carries the high byte as its first field (docs/packets/recipe.md "Sub
    /// widths", carry the byte).
    /// </summary>
    public static class FotomatSub
    {
        /// <summary>C→S GeneratePortraitRequest (the requester's appearance, for a portrait service to render).</summary>
        public const uint GeneratePortraitRequest = 1;

        /// <summary>C→S PortraitDataRequest (a character's stored portrait or headshot).</summary>
        public const uint PortraitDataRequest = 2;

        /// <summary>S→C PlayerImageData (a character's portrait or headshot).</summary>
        public const uint PlayerImageData = 3;
    }
}

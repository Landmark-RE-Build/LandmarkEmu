// RatingBase 0xA7 sub 0x18 (C→S): may the player vote for a contest site (rewrite Phase 4 lane L8; the layout
// Game/Economy/Ratings.cs and the world channel's RatingBroker read by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RatingCanVoteRequest (RatingPacketCanVoteRequest), 0xA7 sub 0x18, C→S (the contest walk-on window, 0.589
    /// FUN_142d2ad00 / 0.695 FUN_142dc8ec0) [P]. Layout: <c>{str category, str item id, str, str, u64}</c>; the item id is
    /// the site id. The server takes the first of the four strings that reads as a number as the site and answers with
    /// <see cref="RatingCanVoteReply"/> (Game/Economy/Ratings, or the world-channel service's RatingBroker).
    /// <para>Lenient, as the server always read it: the strings are read while the body holds them; a body that ends
    /// early sets <see cref="ZoneMessage.Truncated"/> and the server answers for the strings it found. The bytes from the
    /// string that did not read on (or the u64 after the fourth string, never read) are <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Rating, RatingSub.CanVoteRequest, Direction.ToServer)]
    public sealed class RatingCanVoteRequest : ZoneMessage
    {
        /// <summary>The number of strings the request carries.</summary>
        public const int StringCount = 4;

        /// <summary>The strings read (four, or fewer on a body that ends early).</summary>
        public List<string> Strings { get; set; } = new();

        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Strings = new List<string>();
            for (int i = 0; i < StringCount; i++)
            {
                uint before = reader.BytesRemaining;
                try
                {
                    Strings.Add(reader.ReadStr());
                }
                catch (Exception)
                {
                    // A shorter body than expected (as the old readers): the string's bytes stay in the Tail.
                    reader.ReverseBytePosition((int)(before - reader.BytesRemaining));
                    Truncated = true;
                    break;
                }
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // A short body: Strings holds only what Read consumed, the rest is the Tail (docs/packets/recipe.md).
            foreach (string text in Strings)
                writer.WriteStr(text);
            writer.WriteBytes(Tail);
        }
    }
}

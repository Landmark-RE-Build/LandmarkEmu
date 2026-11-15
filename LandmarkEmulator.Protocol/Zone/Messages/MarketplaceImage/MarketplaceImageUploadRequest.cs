// MarketplaceImageBase 0x107 sub 1 (C→S): a design or build-site screenshot upload (rewrite Phase 4 lane L7; the
// layout Game/Construction/Templates.cs read by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UploadRequest, 0x107 sub 1, C→S [P] (0.695 header writer FUN_1431eae30, body writer FUN_1431eaf00; built after a
    /// design save, FUN_14314b380 / FUN_143062ce0, and for a build site's screenshot, Claims.TakeScreenshot). Layout:
    /// <c>{u64 id, u64 second id, str folder, str size, u32, u32 index, u32 length, length × JPEG}</c>. A design shot has
    /// folder "images/templates", size "large" or "small" and the design in both ids; a site shot has folder "" (or
    /// "images/claims…"), the image id ((character &lt;&lt; 32) | time) first and the site second. The client expects no
    /// answer. The server keeps the shot (Game/Construction/Templates.StoreImage, Game/Sites/SiteScreenshots.Store).
    /// <para>Lenient, as the server always read it: the seven header reads run inside a try / catch exactly as the old
    /// hand-written reader did (the reader throws on a short body or a string length past the end), so the same
    /// exceptions are thrown and caught; a header that does not read sets <see cref="ZoneMessage.Truncated"/> with its
    /// message in <see cref="ReadError"/> and the whole body in <see cref="Tail"/>. The JPEG is <see cref="Image"/> when
    /// the body holds <see cref="Length"/> bytes after the header, else null (the server's size cap decides whether that
    /// is an error); every byte after the image (or after the header when the image is missing) is <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.MarketplaceImage, MarketplaceImageSub.UploadRequest, Direction.ToServer)]
    public sealed class MarketplaceImageUploadRequest : ZoneMessage
    {
        /// <summary>The design (design shot) or the image id (site shot).</summary>
        public ulong Id { get; set; }
        /// <summary>The design again (design shot) or the build site (site shot).</summary>
        public ulong SecondId { get; set; }
        /// <summary>"images/templates" for a design, "" (or "images/claims…") for a site.</summary>
        public string Folder { get; set; } = "";
        /// <summary>"large" or "small".</summary>
        public string Size { get; set; } = "";
        /// <summary>Never read by the server [?].</summary>
        public uint Unknown1 { get; set; }
        /// <summary>Which of the shots (0-3).</summary>
        public uint Index { get; set; }
        /// <summary>The JPEG's length as the client announced it.</summary>
        public uint Length { get; set; }
        /// <summary>The JPEG (<see cref="Length"/> bytes), or null when the body ends before it.</summary>
        public byte[] Image { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The reader's message when the header did not read (<see cref="ZoneMessage.Truncated"/>), for the server's log line.</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public string ReadError { get; private set; }

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            try
            {
                Id = reader.ReadU64();
                SecondId = reader.ReadU64();
                Folder = reader.ReadStr();
                Size = reader.ReadStr();
                Unknown1 = reader.ReadU32();
                Index = reader.ReadU32();
                Length = reader.ReadU32();
            }
            catch (Exception e)
            {
                Truncated = true;
                ReadError = e.Message;
                // Everything goes to the Tail, so Write gives back exactly the body (docs/packets/recipe.md "Strict or
                // lenient").
                reader.ReverseBytePosition((int)(start - reader.BytesRemaining));
                Tail = reader.ReadToEnd();
                return;
            }
            Image = Length <= reader.BytesRemaining ? reader.ReadBytes(Length) : null;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Id);
                writer.WriteU64(SecondId);
                writer.WriteStr(Folder);
                writer.WriteStr(Size);
                writer.WriteU32(Unknown1);
                writer.WriteU32(Index);
                writer.WriteU32(Length);
                if (Image != null)
                    writer.WriteBytes(Image);
            }
            writer.WriteBytes(Tail);
        }
    }
}

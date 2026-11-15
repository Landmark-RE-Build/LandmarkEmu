// Fotomat 0x98 sub 2 (C→S): a character's stored portrait or headshot (rewrite Phase 5 wave D1, lane L8; before, the
// legacy FotomatRequest carried the body and Game/Characters/Portraits.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PortraitDataRequest, FotomatBase 0x98 sub 2 (the i16 sub's low byte), C→S [P] (FUN_142ebee10, once per player and
    /// kind; sent for party members and other players shown with a face): <c>{u8 sub high byte (0), u64 character, str
    /// kind}</c>, kind "Headshot" or "Portrait". Answered with <see cref="FotomatPlayerImageData"/> when the character has
    /// a stored image (Game/Characters/Portraits in process, or the commerce service's PortraitService); nothing
    /// otherwise, and the client keeps its default face.
    /// <para>Lenient, as the server always read it: an empty body, or one without the character after the high byte,
    /// reads with <see cref="ZoneMessage.Truncated"/> set (nothing is done). A non-zero <see cref="SubHigh"/> is another
    /// i16 sub of the client's, which the server ignores: the bytes after it are the <see cref="Tail"/>. The kind is read
    /// only when four bytes are left for its length ("" otherwise), then strictly (a kind longer than the body throws).
    /// Bytes after the kind are the <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Fotomat, FotomatSub.PortraitDataRequest, Direction.ToServer)]
    public sealed class FotomatPortraitDataRequest : ZoneMessage
    {
        /// <summary>The i16 sub's high byte (0 in everything the client sends); the header holds the low byte.</summary>
        public byte SubHigh { get; set; }

        /// <summary>The character whose image is asked for.</summary>
        public ulong Character { get; set; }

        /// <summary>"Headshot" or "Portrait" (anything else is not answered).</summary>
        public string Kind { get; set; } = "";

        /// <summary>The bytes after the fields read (see the class remarks).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>The body was empty (not even the high byte). Kept for <see cref="Write"/>.</summary>
        private bool highMissing;

        /// <summary>Fewer than four bytes were left for the kind's length. Kept for <see cref="Write"/>.</summary>
        private bool kindMissing;

        public override void Read(GamePacketReader reader)
        {
            highMissing = !reader.TryReadU8(out byte high);
            if (highMissing)
            {
                Truncated = true;
                return;
            }
            SubHigh = high;
            if (SubHigh != 0 || reader.BytesRemaining < 8)
            {
                Truncated = SubHigh == 0;
                Tail = reader.ReadToEnd();
                return;
            }
            Character = reader.ReadU64();
            kindMissing = reader.BytesRemaining < 4;
            Kind = kindMissing ? "" : reader.ReadStr();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Write mirrors Read on a short body (docs/packets/recipe.md "Strict or lenient"): only the bytes it consumed.
            if (highMissing)
                return;
            writer.WriteU8(SubHigh);
            if (SubHigh == 0 && !Truncated)
            {
                writer.WriteU64(Character);
                if (!kindMissing)
                    writer.WriteStr(Kind);
            }
            writer.WriteBytes(Tail);
        }
    }
}

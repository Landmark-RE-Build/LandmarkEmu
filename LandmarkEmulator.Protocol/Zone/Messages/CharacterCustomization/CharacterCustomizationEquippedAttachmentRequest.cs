// CharacterCustomization 0x11C sub 3 (C→S): EquippedAttachmentRequest (rewrite Phase 4 lane L10, the per-family recipe
// in docs/packets/recipe.md; the legacy SubRequest8 model CharacterCustomizationRequest before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EquippedAttachmentRequest, CharacterCustomizationBase 0x11C sub 3, C→S (0.695): the Parlor asks for the
    /// character's equipped attachments when it opens. Layout: <c>{u64 character}</c> (-1 = self). Answered with
    /// <see cref="CharacterCustomizationEquippedAttachmentReply"/> whatever the body holds (Game.Characters.Barbershop).
    /// <para>Lenient, as the server always took it: a short body reads the character as 0 with
    /// <see cref="ZoneMessage.Truncated"/> set (the body is the <see cref="Tail"/>); bytes after it are the Tail too.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.CharacterCustomization, 0x3, Direction.ToServer)]
    public sealed class CharacterCustomizationEquippedAttachmentRequest : ZoneMessage
    {
        /// <summary>The character whose attachments the Parlor wants (-1 = the sender).</summary>
        public ulong Character { get; set; }
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Truncated = !reader.TryReadU64(out ulong character);
            Character = character;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // A short body: nothing but the Tail (docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
                writer.WriteU64(Character);
            writer.WriteBytes(Tail);
        }
    }
}

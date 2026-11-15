// CharacterCustomization 0x11C sub 4 (S→C): EquippedAttachmentReply (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; written by hand in Game/Characters/Barbershop.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EquippedAttachmentReply, CharacterCustomizationBase 0x11C sub 4, S→C (reader FUN_1430a0cc0): <c>{u32 n, n
    /// CharacterAttachment}</c>, the same records as the attachment list of the full player data; the client keeps them
    /// at customization manager +0x1360 (L34). The Parlor dresses its preview from this list, so it holds what the
    /// character wears (Game.Characters.Barbershop).
    /// </summary>
    [ZoneMessage(ZoneBase.CharacterCustomization, 0x4, Direction.ToClient)]
    public sealed class CharacterCustomizationEquippedAttachmentReply : ZoneMessage
    {
        public List<CharacterAttachment> Attachments { get; set; } = new();

        public override void Read(GamePacketReader reader)
            => Attachments = reader.ReadList(CharacterAttachment.Read, CharacterAttachment.MinimumSize);

        public override void Write(GamePacketWriter writer)
            => writer.WriteList(Attachments, (w, a) => a.Write(w));
    }
}

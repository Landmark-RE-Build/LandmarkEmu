// PlayerUpdate 0x26 sub 0x1B (S→C): CustomizationChange, a character's new look (rewrite Phase 4 lane L10, the per-family
// recipe in docs/packets/recipe.md; written by hand in Game/Characters/Barbershop.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CustomizationChange, PlayerUpdate 0x26 sub 0x1B, S→C (0.695 reader FUN_142c27ad0) [P]: <c>{u64 character, bool,
    /// customization data (FUN_142c18710: slots / skin / string / race / gender), u32 n, n CharacterAttachment}</c>. The
    /// client's case (dispatcher FUN_142cdfa60) finds the entity, for its own player also stores the look in its player
    /// data (FUN_142f160a0), and rebuilds the model with those attachments (FUN_1430a1e60); bool false also refreshes the
    /// actor (FUN_142cd0600 / FUN_142ceb390) [P; I what the refresh is]. Sent to the buyer and the landscape after a
    /// Parlor purchase (Game.Characters.Barbershop).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.CustomizationChange, Direction.ToClient)]
    public sealed class PlayerUpdateCustomizationChange : ZoneMessage
    {
        public ulong Character { get; set; }
        /// <summary>False also refreshes the actor (the server sends false).</summary>
        public bool Flag { get; set; }
        /// <summary>The look: the character's model info (customization data).</summary>
        public LandmarkEmulator.Shared.Network.Message.Model.Shared.CharacterModelInfo Look { get; set; } = new();
        public List<CharacterAttachment> Attachments { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Character = reader.ReadU64();
            Flag = reader.ReadBool();
            Look = new LandmarkEmulator.Shared.Network.Message.Model.Shared.CharacterModelInfo();
            Look.Read(reader);
            Attachments = reader.ReadList(CharacterAttachment.Read, CharacterAttachment.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Character);
            writer.WriteBool(Flag);
            Look.Write(writer);
            writer.WriteList(Attachments, (w, a) => a.Write(w));
        }
    }
}

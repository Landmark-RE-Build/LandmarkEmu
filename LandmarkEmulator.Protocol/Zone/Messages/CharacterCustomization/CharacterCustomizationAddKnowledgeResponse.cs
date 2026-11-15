// CharacterCustomization 0x11C sub 2 (S→C): Parlor options or tints learned (rewrite Phase 4 lane L5, the one sub of
// this family the lane owns; written by hand in Game/Items/Unlockers before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CharacterCustomizationPacketAddKnowledgeResponse, CharacterCustomization 0x11C sub 2, S→C (reader FUN_14368a5d0, as
    /// the old notes give it) [P]. Layout: <c>{u32 n × u32 id, u32 type}</c>, type 3 = appearance options, 4 = tints.
    /// Additive on the client; nothing may follow the type. Sent when a Parlor unlocker is used
    /// (Game/Items/Unlockers.SendAddKnowledge). The family's sub constants are lane L10's (the rest of the family), so the
    /// sub is written here as its number.
    /// </summary>
    [ZoneMessage(ZoneBase.CharacterCustomization, 0x2, Direction.ToClient)]
    public sealed class CharacterCustomizationAddKnowledgeResponse : ZoneMessage
    {
        /// <summary>The option or tint ids learned.</summary>
        public List<uint> Ids { get; set; } = new();
        /// <summary>3 = appearance options, 4 = tints.</summary>
        public uint Type { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Ids = reader.ReadList(r => r.ReadU32(), 4);
            Type = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteList(Ids, (w, id) => w.WriteU32(id));
            writer.WriteU32(Type);
        }
    }
}

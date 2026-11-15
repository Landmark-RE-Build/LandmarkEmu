// PlayerUpdate 0x26 sub 0x65 (S→C): RequestAnimationSelection, an animation selection played on an entity (rewrite
// Phase 4 lane L10, the per-family recipe in docs/packets/recipe.md; written by hand in Game/Characters/Emotes.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// RequestAnimationSelection, PlayerUpdate 0x26 sub 0x65, S→C (0.695 reader FUN_142c2ae00; dispatcher case 100, the
    /// switch runs on sub − 1) [P]: <c>{u64 entity (+0x18), u32 animation selection (+0x20), bool clear sit (+0x24), bool
    /// seated (+0x25)}</c>. The client queues the selection until the entity's actor is ready (FUN_142dfc010). Sent for
    /// players' emotes, stances, moods and loops (Game.Characters.Emotes) and creatures' spawn states and swings
    /// (Game.Npc.Creatures). The client's id table has no constant for the sub; the research trace's coverage table
    /// has it (Tests/Data/client-subs-695.tsv).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, 0x65, Direction.ToClient)]
    public sealed class PlayerUpdateRequestAnimationSelection : ZoneMessage
    {
        public ulong Entity { get; set; }
        /// <summary>The AnimationSelection id.</summary>
        public uint Selection { get; set; }
        /// <summary>True ends a client sit (stances and stand); false for emotes, moods and creatures.</summary>
        public bool ClearSit { get; set; }
        public bool Seated { get; set; }

        /// <summary>The server's one mapping, with the defaults of the old body builder (Emotes.SelectionBody).</summary>
        public static PlayerUpdateRequestAnimationSelection Of(ulong entity, uint selection, bool clearSit = true, bool seated = false)
            => new() { Entity = entity, Selection = selection, ClearSit = clearSit, Seated = seated };

        public override void Read(GamePacketReader reader)
        {
            Entity = reader.ReadU64();
            Selection = reader.ReadU32();
            ClearSit = reader.ReadBool();
            Seated = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Entity);
            writer.WriteU32(Selection);
            writer.WriteBool(ClearSit);
            writer.WriteBool(Seated);
        }
    }
}

// PlayerUpdate 0x26 sub 0x6B (S→C): DynamicInteractionFlagging, entities with interactions (docs/refactor-plan.md, "Packet
// models"; moved to the new form in rewrite Phase 4 lane L10, the per-family recipe in docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Marks entities as having interactions (PlayerUpdate 0x6B, reader FUN_142bb2440, handler FUN_142ee6aa0 sets
    /// entity +0x1461 bit 0x40). The client then asks for their details with <see cref="InteractionInfoRequest"/>.
    /// Layout <c>{bool interactable, u32 n, n u64 guid}</c>. The client's id table spells the sub DyanmicInteractionFlagging.
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.DyanmicInteractionFlagging, Direction.ToClient)]
    public class DynamicInteractionFlagging : ZoneMessage
    {
        public bool Interactable { get; set; } = true;
        public List<ulong> Guids { get; } = new();

        public override void Read(GamePacketReader reader)
        {
            Interactable = reader.ReadBool();
            Guids.Clear();
            Guids.AddRange(reader.ReadList(r => r.ReadU64(), 8));
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBool(Interactable);
            writer.WriteList(Guids, (w, guid) => w.WriteU64(guid));
        }
    }
}

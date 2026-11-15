// Resources 0xC4 sub 1 (S→C): SetCharacterResources (rewrite Phase 5 wave D, lane L10; written by hand in
// Game/Characters/CharacterResources.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetCharacterResources, Resources 0xC4 sub 1, S→C [P]. Header <c>{u16 0xC4, u32 sequence, u8 1}</c>, then
    /// <c>{u64 entity, list&lt;record&gt;}</c> (<see cref="CharacterResourceRecord"/>). The client replaces the entity's
    /// whole resource container with the list (FUN_14361c300 → FUN_14354fa00 → FUN_14354ef20 removes every record first),
    /// so an empty list takes the Life away and with it an NPC's name and health bar. A sub 1 is never held by the
    /// client's hold (FUN_14361cd30). The server sends it only with no records (Game/Characters/CharacterResources.cs
    /// ClearFor).
    /// </summary>
    [ZoneMessage(ZoneBase.Resources, ResourcesSub.SetCharacterResources, Direction.ToClient)]
    public sealed class ResourcesSetCharacterResources : ZoneMessage, IZoneSequenced
    {
        /// <summary>The header's sequence (no part of the body).</summary>
        public uint Sequence { get; set; }
        public ulong Entity { get; set; }
        public List<CharacterResourceRecord> Resources { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Entity = reader.ReadU64();
            Resources = reader.ReadRecords<CharacterResourceRecord>(CharacterResourceRecord.MinimumSize);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Entity);
            writer.WriteRecords(Resources);
        }
    }
}

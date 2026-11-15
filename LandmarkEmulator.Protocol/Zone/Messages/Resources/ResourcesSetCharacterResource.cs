// Resources 0xC4 sub 2 (S→C): SetCharacterResource (rewrite Phase 5 wave D, lane L10; written by hand in
// Game/Characters/CharacterResources.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetCharacterResource, Resources 0xC4 sub 2, S→C (client FUN_143569530; FUN_14361c410 applies it) [P]. Header
    /// <c>{u16 0xC4, u32 sequence, u8 2}</c>, then <c>{u64 entity, record}</c> (<see cref="CharacterResourceRecord"/>).
    /// Creates or replaces the record on any entity the client finds by guid, lightweight or full, props included. The
    /// client holds a sub 2 for a frame when (int)(sequence − its synced clock) &gt; 0 (FUN_14361cd30), so the server
    /// stamps it well behind the clock (Game/Characters/CharacterResources.cs). Sent by CharacterResources (a player's
    /// pools; a creature's, a tree's or another player's Life to a viewer).
    /// </summary>
    [ZoneMessage(ZoneBase.Resources, ResourcesSub.SetCharacterResource, Direction.ToClient)]
    public sealed class ResourcesSetCharacterResource : ZoneMessage, IZoneSequenced
    {
        /// <summary>The header's sequence (no part of the body).</summary>
        public uint Sequence { get; set; }
        public ulong Entity { get; set; }
        public CharacterResourceRecord Resource { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Entity = reader.ReadU64();
            Resource = reader.ReadRecord<CharacterResourceRecord>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Entity);
            Resource.Write(writer);
        }
    }
}

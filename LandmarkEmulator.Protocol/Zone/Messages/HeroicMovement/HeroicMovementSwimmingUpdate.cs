// HeroicMovement 0x105 sub 3: the swim state (rewrite Phase 4 lane L9; the legacy HeroicMovementRequest read it before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// HeroicMovementSwimmingUpdate (the client's SwimmingUpdate), 0x105 sub 3, both directions [P]. Layout:
    /// <c>{u64 entity, u8 flags, f32 depth, [flags &amp; 0x40: f32, f32 heights]}</c>. The server keeps the state as the
    /// bytes after the entity (<see cref="State"/>): it rounds the depth and the heights in place, compares states byte
    /// for byte and relays them at an interval (Game/Combat/HeroicMovement.cs); a state shorter than 5 bytes is only
    /// logged.
    /// <para>Both directions, one layout: the client sends it with its own guid (the writer FUN_142e5eaf0 takes the entity
    /// from the same getter, character +0x278, that the receiving side FUN_142cdc570 compares to skip packets about
    /// itself [P]); the server relays it to the viewers with the sender's guid (Game/Combat/HeroicMovement.cs). Header
    /// reader 0.695 FUN_142c1fd70. The entity is read strictly: a packet too short for it is dropped, as before.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.HeroicMovement, HeroicMovementSub.TypeSwimmingUpdate, Direction.Both)]
    public sealed class HeroicMovementSwimmingUpdate : ZoneMessage
    {
        /// <summary>The moving character: the sender's own guid (C→S), the subject's (S→C).</summary>
        public ulong Entity { get; set; }

        /// <summary>The swim state after the entity: {u8 flags, f32 depth, [f32, f32]}, kept as bytes (see the summary).</summary>
        public byte[] State { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Entity = reader.ReadU64();
            State = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Entity);
            writer.WriteBytes(State);
        }
    }
}

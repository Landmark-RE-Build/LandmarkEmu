// HeroicMovement 0x105 sub 5: a grapple pull arrived (rewrite Phase 4 lane L9; the legacy HeroicMovementRequest read it before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// HeroicMovementHeroicMovement (the client's HeroicMovement type 5), 0x105 sub 5, C→S in practice [P]: a grapple pull
    /// arrived. Layout: <c>{u64 entity, data}</c>; informational, the server only logs it (no client reads sub 5, so
    /// nothing is relayed).
    /// <para>The client sends it with its own guid (the writer FUN_142e5eaf0 takes the entity from the same getter,
    /// character +0x278, that the receiving side FUN_142cdc570 compares to skip packets about itself [P]). Header reader
    /// 0.695 FUN_142c1fd70. The entity is read strictly: a packet too short for it is dropped, as before.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.HeroicMovement, HeroicMovementSub.TypeHeroicMovement, Direction.ToServer)]
    public sealed class HeroicMovementHeroicMovement : ZoneMessage
    {
        /// <summary>The moving character: the sender's own guid.</summary>
        public ulong Entity { get; set; }

        /// <summary>The bytes after the entity, never read.</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Entity = reader.ReadU64();
            Body = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Entity);
            writer.WriteBytes(Body);
        }
    }
}

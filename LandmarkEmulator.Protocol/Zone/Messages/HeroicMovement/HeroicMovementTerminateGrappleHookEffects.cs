// HeroicMovement 0x105 sub 4: the rope ends (rewrite Phase 4 lane L9; the legacy HeroicMovementRequest read it before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// HeroicMovementTerminateGrappleHookEffects (the client's TerminateGrappleHookEffects), 0x105 sub 4, both directions
    /// [P]. Layout: <c>{u64 entity, data}</c>: the server never reads the data; it relays it as it came to the viewers in
    /// range and to every viewer shown the hook, wherever they are now (the rope stays drawn until this arrives).
    /// <para>Both directions, one layout: the client sends it with its own guid (the writer FUN_142e5eaf0 takes the entity
    /// from the same getter, character +0x278, that the receiving side FUN_142cdc570 compares to skip packets about
    /// itself [P]); the server relays it to the viewers with the sender's guid (Game/Combat/HeroicMovement.cs). Header
    /// reader 0.695 FUN_142c1fd70. The entity is read strictly: a packet too short for it is dropped, as before.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.HeroicMovement, HeroicMovementSub.TypeTerminateGrappleHookEffects, Direction.Both)]
    public sealed class HeroicMovementTerminateGrappleHookEffects : ZoneMessage
    {
        /// <summary>The moving character: the sender's own guid (C→S), the subject's (S→C).</summary>
        public ulong Entity { get; set; }

        /// <summary>The bytes after the entity, relayed unread.</summary>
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

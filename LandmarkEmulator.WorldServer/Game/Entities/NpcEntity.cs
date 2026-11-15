// NpcEntity.cs: the fields the server's two kinds of NPC entity, creatures (Creatures.Creature) and pets (Pets.Pet), both
// had, in one base class (rewrite step P7, entity adoption; docs/refactor-plan.md, "The Player entity"). They stay
// public fields, so ref, Interlocked and lambda captures behave as before.

namespace LandmarkEmulator.WorldServer.Game.Entities
{
    /// <summary>
    /// The shared fields of a creature and a pet, and their <see cref="IEntity"/> / <see cref="IMobile"/> faces.
    /// <see cref="Position"/> is in the LOCAL frame, as both kinds' spawn (AddLightweightNpc) and movement packets carry it:
    /// neither adds <see cref="WorldFrame.RemoteOffset"/> (checked by Rules/NpcEntityFrameTests). The entity kind is
    /// <see cref="EntityKind"/>, because both subclasses already have a field named Kind (their creature / pet kind).
    /// </summary>
    public abstract class NpcEntity : IMobile
    {
        /// <summary>The entity's guid (<see cref="EntityGuids"/> has the ranges).</summary>
        public ulong Guid;
        /// <summary>The short id its movement packets use.</summary>
        public uint TransientId;
        /// <summary>The landscape it lives on (a pet: its owner's, unless the owner just changed landscape).</summary>
        public uint Zone;
        /// <summary>Where it is, in the local frame.</summary>
        public Vector3 Position;
        /// <summary>Its facing (radians).</summary>
        public float Yaw;
        /// <summary>Metres per second of the last step; sent so the client plays walk/run instead of sliding.</summary>
        public Vector3 Velocity;
        /// <summary>Moved on the previous step: one that stops gets one zero-velocity update (idle pose).</summary>
        public bool WasMoving;

        /// <summary>Which kind of entity it is.</summary>
        public abstract EntityKind EntityKind { get; }

        ulong IEntity.Guid => Guid;
        uint IEntity.TransientId => TransientId;
        uint IEntity.ZoneId => Zone;
        Vector3 IEntity.Position => Position;
        EntityKind IEntity.Kind => EntityKind;
        Vector3 IMobile.Velocity => Velocity;
    }
}

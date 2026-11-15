// The entity interfaces (docs/refactor-plan.md, "The Player entity"; rewrite step P1a): what players, creatures, pets,
// placed props and the other objects of the client's world have in common. Step P1a only declares them; the Player
// (step P2) and the other kinds (step P7) implement them. No game system takes an IEntity in Part 1 of the rework:
// combat, targeting and visibility stay per kind, because their rules differ per kind.
namespace LandmarkEmulator.WorldServer.Game.Entities
{
    /// <summary>The kinds of entity the server makes (<see cref="EntityGuids"/> has their guid ranges).</summary>
    public enum EntityKind
    {
        Player,
        Creature,
        Pet,
        Prop,
        GatherNode,
        LootChest,
        Outpost,
        Graveyard,
        Spire,
        Starter,
        WarpNode,
        Landmark,
    }

    /// <summary>
    /// Anything with a guid in the client's world. <see cref="Position"/> is in the LOCAL frame, as the PositionUpdate
    /// channel carries it; spawn packets about other entities add <see cref="WorldFrame.RemoteOffset"/>.
    /// </summary>
    public interface IEntity
    {
        ulong Guid { get; }
        /// <summary>The short id movement packets use; 0 for kinds without one.</summary>
        uint TransientId { get; }
        uint ZoneId { get; }
        Vector3 Position { get; }
        EntityKind Kind { get; }
    }

    /// <summary>An entity that moves.</summary>
    public interface IMobile : IEntity
    {
        Vector3 Velocity { get; }
    }

    /// <summary>
    /// An entity with hit points. Read-only in Part 1 of the rework: damage still goes through each kind's own system
    /// (Health, Creatures, Gathering).
    /// </summary>
    public interface ILiving : IEntity
    {
        uint Health { get; }
        uint MaxHealth { get; }
        bool IsDead { get; }
    }

    /// <summary>An entity a client can be shown: the lightweight add, and the full upgrade the client asks for.</summary>
    public interface ISpawnable : IEntity
    {
        IWritable BuildLightweight();
        IWritable BuildFull();
    }
}

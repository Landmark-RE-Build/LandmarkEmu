// Packets every kind of entity shares (rewrite step P1a). The systems still build these by hand at their own sites;
// step P7 points them here (the packet is the same: same model, same fields).
namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public static class EntityPackets
    {
        /// <summary>
        /// Removes an entity from a client's world: PlayerUpdate RemovePlayer, the plain removal (version 0) with the
        /// guid. The client takes it for every kind (players, creatures, pets, props, gathering nodes).
        /// </summary>
        public static PlayerUpdateRemovePlayer Remove(ulong guid) => new() { Guid = guid };
    }
}

// The two position frames of the client's world (rewrite step P1a; the offset was WorldSession.RemoteFrameOffset, which
// read it from here until step P6 removed it): the local frame of the PositionUpdate channel, and the remote frame of
// the packets about other entities.
namespace LandmarkEmulator.WorldServer.Game.Entities
{
    public static class WorldFrame
    {
        /// <summary>
        /// Added to positions sent about other characters: clients subtract the zone origin / 10 from them, while
        /// positions from the PositionUpdate channel are already local. The origin is the one in the
        /// ZoneCoordinateInfo packet (25584000, 20000, 25564500).
        /// </summary>
        public static readonly Vector3 RemoteOffset = new(2558400f, 2000f, 2556450f);

        /// <summary>A local position as packets about other entities carry it.</summary>
        public static Vector3 ToRemote(Vector3 local) => local + RemoteOffset;

        /// <summary>A position from a packet about another entity, in the local frame.</summary>
        public static Vector3 ToLocal(Vector3 remote) => remote - RemoteOffset;
    }
}

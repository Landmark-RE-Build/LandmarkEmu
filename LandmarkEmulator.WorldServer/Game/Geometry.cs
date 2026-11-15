namespace LandmarkEmulator.WorldServer.Game
{
    /// <summary>Small geometry the modules share.</summary>
    public static class Geometry
    {
        /// <summary>The distance between two points on the ground plane (X and Z; height ignored).</summary>
        public static float Flat(Vector3 a, Vector3 b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
    }
}

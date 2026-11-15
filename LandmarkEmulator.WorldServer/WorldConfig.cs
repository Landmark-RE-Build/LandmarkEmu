namespace LandmarkEmulator.WorldServer
{
    /// <summary>The world server's loaded configuration (<see cref="WorldServerConfiguration"/>), for any module.</summary>
    public static class WorldConfig
    {
        /// <summary>Null until the server has loaded WorldServer.json (and in unit tests that never load it).</summary>
        public static WorldServerConfiguration Current => ConfigurationManager<WorldServerConfiguration>.Instance.Config;
    }
}

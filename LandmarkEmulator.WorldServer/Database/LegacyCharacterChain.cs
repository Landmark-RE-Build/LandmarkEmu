// The pre-split character migrations on the world database's connection (database split, docs/refactor-plan.md).
using LandmarkEmulator.Database.Character;

namespace LandmarkEmulator.WorldServer
{
    /// <summary>
    /// <see cref="ILegacyCharacterChain"/> for <see cref="Db.World"/>: the character context on the world database's
    /// connection (<c>DatabaseType.World</c>), whose migrations made every world database before the split.
    /// LandmarkEmulator.Database.World cannot reference the character project, so the world server, which sees both,
    /// supplies it.
    /// </summary>
    public sealed class LegacyCharacterChain : ILegacyCharacterChain
    {
        private readonly IDatabaseConfig config;

        public LegacyCharacterChain(IDatabaseConfig config) => this.config = config;

        public DbContext CreateOnWorldConnection() => new CharacterContext(config, DatabaseType.World);
    }
}

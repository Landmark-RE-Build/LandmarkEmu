// The design-time factory of the world database context (EF Core tools only; the server never uses it).
using Microsoft.EntityFrameworkCore.Design;

namespace LandmarkEmulator.WorldServer.Design
{
    /// <summary>
    /// For "dotnet ef migrations add X --project LandmarkEmulator.Database.World --startup-project
    /// LandmarkEmulator.WorldServer --context WorldContext": a context with a fixed server version (the compose file's
    /// mariadb:11.4), so making a world migration needs no running database.
    /// </summary>
    public class WorldContextFactory : IDesignTimeDbContextFactory<WorldContext>
    {
        public WorldContext CreateDbContext(string[] args)
            => new(new DbContextOptionsBuilder<WorldContext>()
                .UseMySql("server=127.0.0.1;database=lmemu_world_1", new MariaDbServerVersion(new Version(11, 4)))
                .Options);
    }
}

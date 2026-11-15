// How the world database reaches the pre-split character migrations on its own connection (database split).

namespace LandmarkEmulator.Database.World
{
    /// <summary>
    /// The character context (<c>CharacterContext</c>, whose migrations made every world database before the split) on
    /// this world's database connection. This project cannot reference <c>LandmarkEmulator.Database.Character</c> (the
    /// world database must not depend on the character one), so the world server supplies it
    /// (<c>LandmarkEmulator.WorldServer/Database/LegacyCharacterChain.cs</c>).
    /// </summary>
    public interface ILegacyCharacterChain
    {
        /// <summary>A new character context on the world database's connection (the caller disposes it).</summary>
        DbContext CreateOnWorldConnection();
    }
}

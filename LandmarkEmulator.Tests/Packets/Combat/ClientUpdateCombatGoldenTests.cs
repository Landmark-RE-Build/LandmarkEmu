// ClientUpdateCombatGoldenTests.cs: the send-site goldens of the ClientUpdate 0x29 subs the Combat lane sends from its
// own files and that no other golden pins (UpdateStat 6 of CharacterStats, UpdateCalculatedStats of GearStats),
// recorded on the code before those subs got their new-form models (rewrite Phase 4 lane L9, commit A of the per-family
// recipe, docs/packets/recipe.md). Hitpoints 1 and RespawnLocations are pinned by PlayerUpdateCombatGoldenTests.

namespace LandmarkEmulator.Tests.Packets
{
    /// <summary>
    /// <c>Golden/Packets/ClientUpdate/L9-World-&lt;case&gt;.hex</c>: what a player is sent by
    /// <see cref="CharacterStats.SendOwn"/> (the player's own stats, live values) and <see cref="GearStats.Refresh"/> (the
    /// calculated stats after a gear change).
    /// </summary>
    public sealed class ClientUpdateCombatGoldenTests
    {
        private const ulong Guid = 0x7D90_0701;

        [Theory]
        [InlineData("OwnStats")]
        [InlineData("GearRefresh")]
        public void World_Stats_MatchesTheGolden(string name)
        {
            using var world = new FakeWorld(deterministic: true);
            WorldSession player = world.Session(Guid, "Statted");
            try
            {
                if (name == "OwnStats")
                    CharacterStats.SendOwn(player.Player);
                else
                    GearStats.Refresh(player.Player);
                Golden.MatchPackets($"Packets/ClientUpdate/L9-World-{name}", FakeWorld.Drain(player),
                    "ClientUpdate 0x29 UpdateStat 6 (CharacterStats.SendOwn) and the calculated stats of a gear refresh (GearStats.Refresh; ClientUpdateCombatGoldenTests).");
            }
            finally
            {
                GearStats.Forget(player.Player);
                Health.Forget(player.Player);
            }
        }
    }
}

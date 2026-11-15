// PreferencePacketHandler.cs: the PreferencePacket 0x03 family (the client's preference document). Its handler moved
// here unchanged from Core/ClientStateHandler.cs in the pre-Phase-4 fixups, so the family's lane (L10,
// tools/refactor/packet-owners.tsv) converts it in its own folder (docs/refactor-plan.md, "Handlers"); a new-form
// handler since Phase 5 wave D (docs/packets/recipe.md).

namespace LandmarkEmulator.WorldServer.Network.Handlers
{
    /// <summary>PreferencePacket 0x03: the client's preference document (Game.Characters.Preferences).</summary>
    public static class PreferencePacketHandler
    {
        /// <summary>
        /// PreferencePacketClientXml (0x03): the client's preference document (chat windows, action bar lock), sent on
        /// chat window / tab changes and at logout. Stored per character; no reply (Game.Characters.Preferences).
        /// </summary>
        [ZoneMessageHandler]
        public static void PreferencePacketClientXml(WorldSession session, PreferencePacketClientXml preferences)
            => Game.Characters.Preferences.Handle(session.Player, preferences);
    }
}

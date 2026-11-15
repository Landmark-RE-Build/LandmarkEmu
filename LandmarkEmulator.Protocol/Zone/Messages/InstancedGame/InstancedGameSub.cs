// InstancedGame 0x10D: the sub-opcodes, written by hand next to the messages (the client's packet-id tables do not name
// the family's subs, so tools/refactor/zone_subs.py generates none; docs/packets/recipe.md "Before you start").
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes (u32) of InstancedGameBase 0x10D, the site games, named after the client's classes
    /// InstancedGame&lt;name&gt;Packet, 0.695 numbers [P]: the 0.695 client inserted GetConfigurationRequest at 0xD and moved
    /// every 0.589 sub from 0xD up by one (packets-695.md "Changed layouts" A5, coverage-695.md §0x10D; the S→C
    /// dispatcher's cases are sub - 2). Checked with Frida 2026-10-17: PropState must arrive as 0x12. The 0.589 number is
    /// in brackets where it differs.
    /// </summary>
    public static class InstancedGameSub
    {
        /// <summary>InstancedGameAdminMonitorPacket (S→C).</summary>
        public const uint AdminMonitor = 2;
        public const uint Scoreboard = 3;
        public const uint PropRecipe = 4;
        public const uint PropRecipeRequest = 5;
        public const uint State = 6;
        public const uint Event = 7;
        /// <summary>InstancedGameRequestPacket, both directions.</summary>
        public const uint Request = 8;
        public const uint Hud = 9;
        public const uint PropRequest = 0xA;
        public const uint PropRemove = 0xB;
        /// <summary>0.695 only.</summary>
        public const uint GetConfigurationRequest = 0xD;
        /// <summary>[0xD]</summary>
        public const uint GetConfigurationResponse = 0xE;
        /// <summary>[0xE]</summary>
        public const uint SetConfigurationRequest = 0xF;
        /// <summary>InstancedGameStartRequest, the editor's Enable [0xF].</summary>
        public const uint StartRequest = 0x10;
        /// <summary>InstancedGameEndRequest, the editor's Disable [0x10].</summary>
        public const uint EndRequest = 0x11;
        /// <summary>[0x11]</summary>
        public const uint PropState = 0x12;
        /// <summary>[0x12]</summary>
        public const uint PropInteraction = 0x13;
        /// <summary>[0x13]</summary>
        public const uint PlayerRemoval = 0x14;
        /// <summary>[0x14]</summary>
        public const uint TeamMembers = 0x15;
        /// <summary>Both directions [0x15].</summary>
        public const uint ObserverRegistration = 0x16;
        /// <summary>InstancedGameUpdatePlayerFlagsPacket (S→C, not sent) [0x16].</summary>
        public const uint UpdatePlayerFlags = 0x17;
        /// <summary>0.695 only.</summary>
        public const uint AddOrRemoveRuleRequest = 0x18;
        /// <summary>0.695 only.</summary>
        public const uint MatchmakingRequest = 0x19;
        /// <summary>0.695 only.</summary>
        public const uint MatchmakingUpdate = 0x1A;
    }
}

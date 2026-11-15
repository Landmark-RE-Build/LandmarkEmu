// The sub-opcodes of the Teleport family 0xFC the server reads or sends (rewrite Phase 4 lane L11, the per-family
// recipe in docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of TeleportBase 0xFC (u8 sub, both directions) that the server reads or sends. Written by hand,
    /// next to the family's messages: the client's packet-id tables do not list this family, so tools/refactor/zone_subs.py
    /// generates no <c>Zone/Subs/TeleportSub.cs</c>. The names are the client's packet classes without their
    /// <c>PacketTeleport</c> prefix (the numbers the server has always used, as in 0.695).
    /// </summary>
    public static class TeleportSub
    {
        /// <summary>S→C: the player stands at a warp node (<see cref="TeleportActivateTerminal"/>).</summary>
        public const uint ActivateTerminal = 0x1;
        /// <summary>C→S: the Travel window's Other Worlds (<see cref="TeleportRequestLocations"/>).</summary>
        public const uint RequestLocations = 0x2;
        /// <summary>S→C: the answer, the worlds and their landscapes (<see cref="TeleportLocations"/>).</summary>
        public const uint Locations = 0x3;
        /// <summary>C→S: travel to a landscape (<see cref="TeleportRequest"/>).</summary>
        public const uint Request = 0x4;
        /// <summary>S→C: the travel queue's turn (<see cref="TeleportPostQueueNotify"/>).</summary>
        public const uint PostQueueNotify = 0x5;
        /// <summary>C→S: the queue's Accept (<see cref="TeleportToQueuedLocation"/>).</summary>
        public const uint ToQueuedLocation = 0x6;
        /// <summary>C→S: the queue's Decline / Cancel (<see cref="TeleportCancelQueue"/>).</summary>
        public const uint CancelQueue = 0x7;
        /// <summary>C→S: the game editor's Go To (<see cref="TeleportIntraZoneRequest"/>).</summary>
        public const uint IntraZoneRequest = 0x8;
        /// <summary>C→S: a teleporter area's effect (<see cref="TeleportPlayEffectRequest"/>).</summary>
        public const uint PlayEffectRequest = 0x9;
        /// <summary>C→S: a teleporter area's hop (<see cref="TeleportManagedRequest"/>).</summary>
        public const uint ManagedRequest = 0xA;
        /// <summary>C→S: Travel → An Underground Adventure (<see cref="TeleportRandomUndergroundRequest"/>).</summary>
        public const uint RandomUndergroundRequest = 0xB;
        /// <summary>S→C: the Lost Crystal's "Eureka!" dialog (<see cref="TeleportNextUndergroundOffer"/>).</summary>
        public const uint NextUndergroundOffer = 0xC;
        /// <summary>C→S: that dialog accepted (<see cref="TeleportNextUndergroundReply"/>).</summary>
        public const uint NextUndergroundReply = 0xD;
    }
}

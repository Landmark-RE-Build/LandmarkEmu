// GameScripting 0x111: the sub-opcodes, written by hand next to the messages (the client's packet-id tables do not name
// the family's subs, so tools/refactor/zone_subs.py generates none; docs/packets/recipe.md "Before you start").
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes (u8) of GameScriptingBase 0x111, the ObjectScripting packets of the story tools' Links, named after
    /// the client's classes ObjectScriptingPacket&lt;name&gt;: the replies 1-11, then the requests 0x0C-0x16 in the same
    /// order.
    /// </summary>
    public static class GameScriptingSub
    {
        public const uint SupportedObjectsResponse = 1;
        public const uint SupportedEventsResponse = 2;
        public const uint SupportedActionsResponse = 3;
        public const uint SupportedActionsEventsAndDefaultsResponse = 4;
        public const uint AddBindingResponse = 5;
        public const uint ListBindingsResponse = 6;
        public const uint RemoveBindingResponse = 7;
        public const uint RemoveAllBindingsResponse = 8;
        public const uint RestoreDefaultsResponse = 9;
        public const uint PotentialLinkResponse = 10;
        public const uint RemoveAddBindingResponse = 11;
        public const uint SupportedObjectsRequest = 0x0C;
        public const uint SupportedEventsRequest = 0x0D;
        public const uint SupportedActionsRequest = 0x0E;
        public const uint SupportedActionsEventsAndDefaultsRequest = 0x0F;
        public const uint AddBindingRequest = 0x10;
        public const uint ListBindingsRequest = 0x11;
        public const uint RemoveBindingRequest = 0x12;
        public const uint RemoveAllBindingsRequest = 0x13;
        public const uint RestoreDefaultsRequest = 0x14;
        public const uint PotentialLinkRequest = 0x15;
        public const uint RemoveAddBindingRequest = 0x16;
    }
}

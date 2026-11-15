// GameScripting 0x111 sub 0x0E (C→S): the actions a prop offers as a Link target (rewrite Phase 4 lane L6; the read Game/Games/StoryTools.Handle did by
// hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketSupportedActionsRequest, 0x111 sub 0x0E, C→S [P]. Layout: <c>{u64 prop, u32}</c>; the u32 (not known) is in the <see cref="ObjectScriptingPropRequest.Tail"/>, the server never read it
    /// (<see cref="ObjectScriptingPropRequest"/>). Answered with <see cref="ObjectScriptingSupportedActionsResponse"/> (sub 3).
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.SupportedActionsRequest, Direction.ToServer)]
    public sealed class ObjectScriptingSupportedActionsRequest : ObjectScriptingPropRequest { }
}

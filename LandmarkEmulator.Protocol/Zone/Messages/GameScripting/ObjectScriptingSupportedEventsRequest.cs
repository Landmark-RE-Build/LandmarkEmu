// GameScripting 0x111 sub 0x0D (C→S): the events a prop offers as a Link source (rewrite Phase 4 lane L6; the read Game/Games/StoryTools.Handle did by
// hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketSupportedEventsRequest, 0x111 sub 0x0D, C→S [P]. Layout: <c>{u64 prop}</c>
    /// (<see cref="ObjectScriptingPropRequest"/>). Answered with <see cref="ObjectScriptingSupportedEventsResponse"/> (sub 2).
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.SupportedEventsRequest, Direction.ToServer)]
    public sealed class ObjectScriptingSupportedEventsRequest : ObjectScriptingPropRequest { }
}

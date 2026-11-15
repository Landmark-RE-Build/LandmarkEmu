// GameScripting 0x111 sub 0x11 (C→S): a prop's Links (rewrite Phase 4 lane L6; the read Game/Games/StoryTools.Handle did by
// hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketListBindingsRequest, 0x111 sub 0x11, C→S [P]. Layout: <c>{u64 prop}</c>
    /// (<see cref="ObjectScriptingPropRequest"/>). Answered with <see cref="ObjectScriptingListBindingsResponse"/> (sub 6): the Links the prop is the source or the target of.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.ListBindingsRequest, Direction.ToServer)]
    public sealed class ObjectScriptingListBindingsRequest : ObjectScriptingPropRequest { }
}

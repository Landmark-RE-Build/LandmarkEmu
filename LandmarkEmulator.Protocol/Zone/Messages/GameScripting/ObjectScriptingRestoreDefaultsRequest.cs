// GameScripting 0x111 sub 0x14 (C→S): restore a prop's default Links (rewrite Phase 4 lane L6; the read Game/Games/StoryTools.Handle did by
// hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketRestoreDefaultsRequest, 0x111 sub 0x14, C→S [P]. Layout: <c>{u64 prop}</c>
    /// (<see cref="ObjectScriptingPropRequest"/>). The server has no default Links, so it clears the prop's Links as for RemoveAllBindings. Answered with <see cref="ObjectScriptingRestoreDefaultsResponse"/> (sub 9).
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.RestoreDefaultsRequest, Direction.ToServer)]
    public sealed class ObjectScriptingRestoreDefaultsRequest : ObjectScriptingPropRequest { }
}

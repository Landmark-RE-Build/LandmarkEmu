// GameScripting 0x111 sub 0x13 (C→S): remove every Link of a prop (rewrite Phase 4 lane L6; the read Game/Games/StoryTools.Handle did by
// hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketRemoveAllBindingsRequest, 0x111 sub 0x13, C→S [P]. Layout: <c>{u64 prop}</c>
    /// (<see cref="ObjectScriptingPropRequest"/>). Answered with <see cref="ObjectScriptingRemoveAllBindingsResponse"/> (sub 8).
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.RemoveAllBindingsRequest, Direction.ToServer)]
    public sealed class ObjectScriptingRemoveAllBindingsRequest : ObjectScriptingPropRequest { }
}

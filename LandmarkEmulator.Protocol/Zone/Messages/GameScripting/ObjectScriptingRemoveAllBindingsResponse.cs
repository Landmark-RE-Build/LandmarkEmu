// GameScripting 0x111 sub 8 (S→C): the answer to RemoveAllBindings (rewrite Phase 4 lane L6; the layout Game/Games/StoryTools.Handle wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketRemoveAllBindingsResponse, 0x111 sub 8, S→C [P]. Layout: <c>{u64 prop, u32 result}</c>
    /// (<see cref="ObjectScriptingPropResponse"/>); the answer to <see cref="ObjectScriptingRemoveAllBindingsRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.RemoveAllBindingsResponse, Direction.ToClient)]
    public sealed class ObjectScriptingRemoveAllBindingsResponse : ObjectScriptingPropResponse { }
}

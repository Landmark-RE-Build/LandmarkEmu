// GameScripting 0x111 sub 9 (S→C): the answer to RestoreDefaults (rewrite Phase 4 lane L6; the layout Game/Games/StoryTools.Handle wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketRestoreDefaultsResponse, 0x111 sub 9, S→C [P]. Layout: <c>{u64 prop, u32 result}</c>
    /// (<see cref="ObjectScriptingPropResponse"/>); the answer to <see cref="ObjectScriptingRestoreDefaultsRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.RestoreDefaultsResponse, Direction.ToClient)]
    public sealed class ObjectScriptingRestoreDefaultsResponse : ObjectScriptingPropResponse { }
}

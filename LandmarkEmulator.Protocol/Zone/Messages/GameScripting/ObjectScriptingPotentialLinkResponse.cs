// GameScripting 0x111 sub 10 (S→C): may this prop be a Link target (rewrite Phase 4 lane L6; the layout Game/Games/StoryTools.Handle wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketPotentialLinkResponse, 0x111 sub 10, S→C [P]. Layout: <c>{u64 prop, u32 result}</c>
    /// (<see cref="ObjectScriptingPropResponse"/>); the answer to <see cref="ObjectScriptingPotentialLinkRequest"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.PotentialLinkResponse, Direction.ToClient)]
    public sealed class ObjectScriptingPotentialLinkResponse : ObjectScriptingPropResponse { }
}

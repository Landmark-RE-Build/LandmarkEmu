// GameScripting 0x111 sub 0x15 (C→S): may this prop be a Link target (rewrite Phase 4 lane L6; the read Game/Games/StoryTools.Handle did by
// hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketPotentialLinkRequest, 0x111 sub 0x15, C→S [P]. Layout: <c>{u64 prop, u32 flag, u32}</c>; the two u32 (not known) are in the <see cref="ObjectScriptingPropRequest.Tail"/>, the server never read them
    /// (<see cref="ObjectScriptingPropRequest"/>). Answered with <see cref="ObjectScriptingPotentialLinkResponse"/> (sub 10): yes when it has actions and the player may edit it.
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.PotentialLinkRequest, Direction.ToServer)]
    public sealed class ObjectScriptingPotentialLinkRequest : ObjectScriptingPropRequest { }
}

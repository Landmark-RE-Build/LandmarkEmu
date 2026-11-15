// GameScripting 0x111 sub 0x0F (C→S): a prop's actions, events and default Links (rewrite Phase 4 lane L6; the read Game/Games/StoryTools.Handle did by
// hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ObjectScriptingPacketSupportedActionsEventsAndDefaultsRequest, 0x111 sub 0x0F, C→S [P]. Layout: <c>{u64 prop}</c>
    /// (<see cref="ObjectScriptingPropRequest"/>). Sent by the prop menu's Script button (Prop.SetupScript FUN_1435fafc0 → FUN_142f489e0): the menu closed, so the server takes its name label down first. Answered with <see cref="ObjectScriptingSupportedActionsEventsAndDefaultsResponse"/> (sub 4).
    /// </summary>
    [ZoneMessage(ZoneBase.GameScripting, GameScriptingSub.SupportedActionsEventsAndDefaultsRequest, Direction.ToServer)]
    public sealed class ObjectScriptingSupportedActionsEventsAndDefaultsRequest : ObjectScriptingPropRequest { }
}

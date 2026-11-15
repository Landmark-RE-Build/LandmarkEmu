// Command 0x1E sub 0x4CF (C→S): the admin /friend forceadd (rewrite Phase 5, lane L13; the layout is CommandForceFriendRequest's).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketForceAddFriendRequest, Command 0x1E sub 0x4CF, C→S: put the target on the owner's friends list
    /// without a request (see <see cref="CommandForceFriendRequest"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ForceAddFriendRequest, Direction.ToServer)]
    public sealed class CommandForceAddFriendRequest : CommandForceFriendRequest
    {
    }
}

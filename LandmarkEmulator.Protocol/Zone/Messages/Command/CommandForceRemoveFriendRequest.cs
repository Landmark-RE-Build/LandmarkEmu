// Command 0x1E sub 0x4D0 (C→S): the admin /friend remove (rewrite Phase 5, lane L13; the layout is CommandForceFriendRequest's).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketForceRemoveFriendRequest, Command 0x1E sub 0x4D0, C→S: take the target off the owner's friends list,
    /// as the owner's own RemoveFriendRequest would (see <see cref="CommandForceFriendRequest"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.ForceRemoveFriendRequest, Direction.ToServer)]
    public sealed class CommandForceRemoveFriendRequest : CommandForceFriendRequest
    {
    }
}

// Command 0x1E sub 0x4FF (C→S): /item overflow and unoverflow (rewrite Phase 5, lane L13; the layout is CommandItemMoveById's).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>PacketOverflowItemById, Command 0x1E sub 0x4FF, C→S: /item overflow and unoverflow (see <see cref="CommandItemMoveById"/>).</summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.OverflowItemById, Direction.ToServer)]
    public sealed class CommandOverflowItemById : CommandItemMoveById
    {
    }
}

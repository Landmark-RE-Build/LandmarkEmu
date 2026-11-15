// Command 0x1E sub 0x4F4 (C→S): /item collect and uncollect (rewrite Phase 5, lane L13; the layout is CommandItemMoveById's).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>PacketCollectionItemById, Command 0x1E sub 0x4F4, C→S: /item collect and uncollect (see <see cref="CommandItemMoveById"/>).</summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.CollectionItemById, Direction.ToServer)]
    public sealed class CommandCollectionItemById : CommandItemMoveById
    {
    }
}

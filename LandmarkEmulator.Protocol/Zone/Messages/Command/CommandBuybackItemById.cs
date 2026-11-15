// Command 0x1E sub 0x500 (C→S): /item buyback and unbuyback (rewrite Phase 5, lane L13; the layout is CommandItemMoveById's).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>PacketBuybackItemById, Command 0x1E sub 0x500, C→S: /item buyback and unbuyback (see <see cref="CommandItemMoveById"/>).</summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.BuybackItemById, Direction.ToServer)]
    public sealed class CommandBuybackItemById : CommandItemMoveById
    {
    }
}

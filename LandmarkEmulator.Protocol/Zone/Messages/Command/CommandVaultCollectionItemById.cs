// Command 0x1E sub 0x4FA (C→S): /item vaultcollect and vaultuncollect (rewrite Phase 5, lane L13; the layout is CommandItemMoveById's).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>PacketVaultCollectionItemById, Command 0x1E sub 0x4FA, C→S (the id table has no name at 0x4FA; named after the client class): /item vaultcollect and vaultuncollect (see <see cref="CommandItemMoveById"/>).</summary>
    [ZoneMessage(ZoneBase.Command, 0x4FA, Direction.ToServer)]
    public sealed class CommandVaultCollectionItemById : CommandItemMoveById
    {
    }
}

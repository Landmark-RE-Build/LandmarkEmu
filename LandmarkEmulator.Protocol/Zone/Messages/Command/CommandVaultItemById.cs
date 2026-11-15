// Command 0x1E sub 0x4F2 (C→S): /item vault and unvault (rewrite Phase 5, lane L13; the layout is CommandItemMoveById's).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>PacketVaultItemById, Command 0x1E sub 0x4F2, C→S: /item vault and unvault (see <see cref="CommandItemMoveById"/>).</summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.VaultItemById, Direction.ToServer)]
    public sealed class CommandVaultItemById : CommandItemMoveById
    {
    }
}

// Command 0x1E sub 0x50 (S→C): open the vault window (rewrite Phase 5, lane L13; Game/Items/Vaults.cs built it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CommandPacketInteractionVault, Command 0x1E sub 0x50, S→C (0.695 FUN_1433120f0 → FUN_142e84350) [P]. Layout:
    /// <c>{u64 vault entity}</c>. The client remembers the entity, closes the window when the player walks away (vault
    /// close distance 10 m) and fires GameEvents:OnOpenVaultWindow. Sent when a vault prop is used (Game/Items/Vaults.cs).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.InteractionVault, Direction.ToClient)]
    public sealed class CommandInteractionVault : ZoneMessage
    {
        public ulong Vault { get; set; }

        public override void Read(GamePacketReader reader) => Vault = reader.ReadU64();

        public override void Write(GamePacketWriter writer) => writer.WriteU64(Vault);
    }
}

// Command 0x1E sub 0x4B5 (S→C): the answer to the admin /target lookup (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs wrote it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminPacketVerifyAdminTarget, Command 0x1E sub 0x4B5, S→C: the character the server found for
    /// <see cref="CommandVerifyAdminTargetRequest"/>. Read by FUN_1433919c0 [P]: <c>{u64 guid, str name}</c>; the handler
    /// FUN_1433bf9b0 (admin-gated) sets the admin target to the guid and prints "Admin Target set to Guid: %llu"; the string
    /// is read and not used.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.VerifyAdminTarget, Direction.ToClient)]
    public sealed class CommandVerifyAdminTarget : ZoneMessage
    {
        public ulong Guid { get; set; }
        public string Name { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Name = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteStr(Name);
        }
    }
}

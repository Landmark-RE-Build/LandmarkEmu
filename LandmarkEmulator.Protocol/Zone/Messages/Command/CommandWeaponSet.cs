// Command 0x1E sub 0x4EE (C→S): the admin /weaponset (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketWeaponSet, Command 0x1E sub 0x4EE, C→S (command FUN_1433b64e0, writer FUN_14338c5c0) [P].
    /// Layout: <c>{u64 target, str command, str args, tail}</c> (+0x20 the admin target or the invalid guid, +0x28,
    /// +0x40); the client prints "Processing weapon set command=[%s] args=[%s]". Read leniently, never throwing
    /// (CommandAdminReads): a body that ends before the last field is all <see cref="Tail"/>, with <see
    /// cref="ZoneMessage.Truncated"/> set, and the admin gate runs before the old failure path
    /// (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.WeaponSet, Direction.ToServer)]
    public sealed class CommandWeaponSet : ZoneMessage
    {
        public ulong Target { get; set; }
        /// <summary>profile, equip, cycle, dump, select ...</summary>
        public string Command { get; set; } = "";
        public string Arguments { get; set; } = "";

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU64(out ulong target)
                && reader.TryReadStr(out string command)
                && reader.TryReadStr(out string arguments)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Target = target;
            Command = command;
            Arguments = arguments;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Target);
                writer.WriteStr(Command);
                writer.WriteStr(Arguments);
            }
            writer.WriteBytes(Tail);
        }
    }
}

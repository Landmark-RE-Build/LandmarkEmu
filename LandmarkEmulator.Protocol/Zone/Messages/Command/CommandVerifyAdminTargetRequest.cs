// Command 0x1E sub 0x4B5 (C→S): the admin /target lookup (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminPacketVerifyAdminTarget, Command 0x1E sub 0x4B5, C→S: /target (and /gm target) when the character is not in
    /// view (command FUN_1433a7420, writer FUN_14338c780) [P]. Layout: <c>{u64 guid, str name, tail}</c>: the guid at
    /// +0x20 (the parsed guid, else the invalid guid), the name at +0x28 (StringFixed&lt;32&gt;). The answer is the
    /// same sub, <see cref="CommandVerifyAdminTarget"/>. Read leniently, never throwing (CommandAdminReads): a body
    /// that ends before the last field is all <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set, and the
    /// admin gate runs before the old failure path (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.VerifyAdminTarget, Direction.ToServer)]
    public sealed class CommandVerifyAdminTargetRequest : ZoneMessage
    {
        /// <summary>The typed guid, or the client's no-guid value (0).</summary>
        public ulong Guid { get; set; }
        /// <summary>The typed name.</summary>
        public string Name { get; set; } = "";

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU64(out ulong guid) && reader.TryReadStr(out string name)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Guid = guid;
            Name = name;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU64(Guid);
                writer.WriteStr(Name);
            }
            writer.WriteBytes(Tail);
        }
    }
}

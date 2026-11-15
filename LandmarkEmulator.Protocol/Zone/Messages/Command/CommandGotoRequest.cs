// Command 0x1E sub 0x42E (C→S): the admin /goto (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketGotoRequest, Command 0x1E sub 0x42E, C→S (0.695 command FUN_1433a7d70, writer FUN_14338a3c0)
    /// [P]. Layout: <c>{u64 guid, str name, tail}</c>: the guid at +0x20 (the typed guid, else the admin target, else
    /// the invalid guid), the name at +0x28 (StringFixed&lt;64&gt;: the typed name, empty when a guid was given); the
    /// u64 at +0x88 that follows (never assigned by the command: 0 or garbage) was never read and is part of the <see
    /// cref="Tail"/>. Read leniently, never throwing (CommandAdminReads): a body that ends before the last field is all
    /// <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set, and the admin gate runs before the old failure
    /// path (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.GotoRequest, Direction.ToServer)]
    public sealed class CommandGotoRequest : ZoneMessage
    {
        /// <summary>The player's guid, or the client's no-guid value (0).</summary>
        public ulong Guid { get; set; }
        /// <summary>The typed name (exact, prefix or substring).</summary>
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

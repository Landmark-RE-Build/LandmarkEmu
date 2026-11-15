// Command 0x1E sub 0x430 (C→S): the admin /goto waypoint (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketGotoWaypointRequest, Command 0x1E sub 0x430 (the id table's spelling), C→S (ctor
    /// FUN_1433960f0, writer FUN_14338a580) [P]. Layout: <c>{u64 guid, str name, tail}</c>: the guid at +0x20 (the
    /// admin's own guid when no target was typed, else the typed guid / admin target), the name at +0x28
    /// (StringFixed&lt;64&gt;). Read leniently, never throwing (CommandAdminReads): a body that ends before the last
    /// field is all <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set, and the admin gate runs before
    /// the old failure path (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.GotoWapointRequest, Direction.ToServer)]
    public sealed class CommandGotoWapointRequest : ZoneMessage
    {
        /// <summary>Whose waypoint: a player's guid.</summary>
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

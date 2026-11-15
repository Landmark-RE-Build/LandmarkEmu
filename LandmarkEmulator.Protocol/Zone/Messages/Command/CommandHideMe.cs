// Command 0x1E sub 0x458 (C→S): the admin /hideme (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketHideMe, Command 0x1E sub 0x458, C→S (command FUN_1433ac520, writer FUN_14338a730) [P]: u8 hide
    /// at +0x20. Without an argument the client toggles from its own entity's visibility bit (bit 31 of the u32 at entity
    /// +0xa20: visible → 1 = hide).
    /// Layout: <c>{[u8 hide], tail}</c>. Read leniently, never throwing: an empty body has no <see cref="Hide"/>
    /// (<see cref="HasHide"/> false), which the server takes as "off", as before.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.HideMe, Direction.ToServer)]
    public sealed class CommandHideMe : ZoneMessage
    {
        /// <summary>The body held the byte.</summary>
        public bool HasHide { get; set; }

        /// <summary>Non-zero: hide.</summary>
        public byte Hide { get; set; }

        /// <summary>The rest of the body (bytes the server never read).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            HasHide = reader.TryReadU8(out byte hide);
            Hide = hide;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (HasHide)
                writer.WriteU8(Hide);
            writer.WriteBytes(Tail);
        }
    }
}

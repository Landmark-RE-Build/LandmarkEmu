// Command 0x1E sub 0x4F1 (C→S): the admin free-fly hide (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketFreeFlyHide, Command 0x1E sub 0x4F1, C→S (command FUN_1433a5d80, writer FUN_143389e90) [P]: u8
    /// hide at +0x20. Without an argument the client toggles from bit 35 of the u64 at its entity +0xa20 (another
    /// visibility bit than /hideme's bit 31); what live hid is not proven (OPEN-LEADS L107).
    /// Layout: <c>{[u8 hide], tail}</c>. Read leniently, never throwing: an empty body has no <see cref="Hide"/>
    /// (<see cref="HasHide"/> false), which the server takes as "off", as before.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.FreeFlyHide, Direction.ToServer)]
    public sealed class CommandFreeFlyHide : ZoneMessage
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

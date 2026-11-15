// CommandAdminReads.cs: the reads that never throw, for the admin subs of Command 0x1E (rewrite Phase 5, lane L13).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// Reads for the admin subs of Command 0x1E (0x3EA-0x500), whose Read must never throw: the zone server checks the
    /// admin flag only after the read (WorldServer Game/Operations/AdminCommands.Run), so a short body from a player is
    /// refused like any other request of theirs, and a short body from an admin fails the way the old hand-written reads
    /// failed there (logged, and the admin told). A model reads its fields with the <c>TryRead*</c> helpers; when one does
    /// not fit, it sets <see cref="ZoneMessage.Truncated"/> and keeps the whole body as its <c>Tail</c> (<see cref="Rewind"/>).
    /// </summary>
    internal static class CommandAdminReads
    {
        /// <summary>A string (u32 length, then UTF-8 bytes); false, with the reader where it was, when it does not fit.</summary>
        public static bool TryReadStr(this GamePacketReader reader, out string value)
        {
            value = "";
            if (reader.BytesRemaining < 4)
                return false;
            uint length = reader.ReadU32();
            if (reader.BytesRemaining < length)
            {
                reader.ReverseBytePosition(4);
                return false;
            }
            reader.ReverseBytePosition(4);
            value = reader.ReadStr();
            return true;
        }

        /// <summary>A name block (<see cref="NameBlock"/>: 3 × u32, two strings); false, with the reader where it was, when it does not fit.</summary>
        public static bool TryReadNameBlock(this GamePacketReader reader, out NameBlock value)
        {
            value = null;
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU32(out uint unknown0) && reader.TryReadU32(out uint unknown1) && reader.TryReadU32(out uint unknown2)
                && reader.TryReadStr(out string first) && reader.TryReadStr(out string last)))
            {
                MoveBack(reader, start);
                return false;
            }
            value = new NameBlock { Unknown0 = unknown0, Unknown1 = unknown1, Unknown2 = unknown2, First = first, Last = last };
            return true;
        }

        /// <summary>
        /// Moves the reader back to where it was when <paramref name="start"/> (its <see cref="GamePacketReader.BytesRemaining"/>
        /// then) was taken and returns every byte from there: the Tail of a body that ended early.
        /// </summary>
        public static byte[] Rewind(GamePacketReader reader, uint start)
        {
            MoveBack(reader, start);
            return reader.ReadToEnd();
        }

        /// <summary>Moves the reader back to where it was when <paramref name="start"/> was taken.</summary>
        private static void MoveBack(GamePacketReader reader, uint start) => reader.ReverseBytePosition((int)(start - reader.BytesRemaining));
    }
}

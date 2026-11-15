// PropReplyStatus.cs: the reply status block shared by the PropBase server replies that the definition codecs cover
// (rewrite step S2; docs/refactor-plan.md, "Static data"): a bool, and an error code and a u64 only when it is false.

namespace LandmarkEmulator.Protocol.Zone.Records
{
    /// <summary>
    /// The status block of a PropBase reply (client reader FUN_142fa8940, called after the base header's u64): bool
    /// success; only when it is false a u32 error code (reply +0x24) and a u64 (reply +0x28, meaning not traced) follow.
    /// <see cref="PropBaseList"/> and <see cref="PropTintPalette"/> keep the three values as their own properties (so the
    /// definition JSON can hold them in its envelope); this helper is the one place that reads and writes them.
    /// </summary>
    internal static class PropReplyStatus
    {
        /// <summary>Reads the block. The error fields are 0 when <paramref name="success"/> is true (they are not on the wire).</summary>
        public static void Read(GamePacketReader reader, out bool success, out uint errorCode, out ulong unknown28)
        {
            success = reader.ReadBool();
            errorCode = 0;
            unknown28 = 0;
            if (!success)
            {
                errorCode = reader.ReadUInt();
                unknown28 = reader.ReadULong();
            }
        }

        /// <summary>Writes the block: the error fields only when <paramref name="success"/> is false (otherwise ignored).</summary>
        public static void Write(GamePacketWriter writer, bool success, uint errorCode, ulong unknown28)
        {
            writer.Write(success);
            if (!success)
            {
                writer.Write(errorCode);
                writer.Write(unknown28);
            }
        }
    }
}

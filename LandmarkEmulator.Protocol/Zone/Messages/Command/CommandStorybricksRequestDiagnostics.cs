// Command 0x1E sub 0x4FC (C→S): the Storybricks diagnostics request (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.Monitor.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketStorybricksRequestDiagnostics, Command 0x1E sub 0x4FC, C→S (sender FUN_1432040a0) [P]: u64 admin
    /// target guid (+0x20), u8 flag (+0x28): 0 from monitor page 30 / 31 (FUN_14321c900), 1 from
    /// ClientStorybricksDebugManager's 5 s update FUN_14352d160. Its consumer FUN_14352d770 → FUN_14352f060
    /// ("DebugData_AI_SelectedCharacterInfo") is unreferenced, so no reply is read [P]. Layout: <c>{[u64 target], [u8 flag],
    /// tail}</c>, read leniently as before: a field the body does not hold is 0 (<see cref="HasTarget"/>, <see cref="HasFlag"/>).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.StorybricksRequestDiagnostics, Direction.ToServer)]
    public sealed class CommandStorybricksRequestDiagnostics : ZoneMessage
    {
        /// <summary>The body held the target (8 bytes or more).</summary>
        public bool HasTarget { get; set; }

        public ulong Target { get; set; }

        /// <summary>The body held the flag too (9 bytes or more).</summary>
        public bool HasFlag { get; set; }

        public byte Flag { get; set; }

        /// <summary>The rest of the body (bytes the server never read).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            HasTarget = reader.TryReadU64(out ulong target);
            Target = target;
            if (HasTarget)
            {
                HasFlag = reader.TryReadU8(out byte flag);
                Flag = flag;
            }
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (HasTarget)
            {
                writer.WriteU64(Target);
                if (HasFlag)
                    writer.WriteU8(Flag);
            }
            writer.WriteBytes(Tail);
        }
    }
}

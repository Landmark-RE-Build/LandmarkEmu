// Command 0x1E sub 0x429 (C→S): the admin /servertime and /zonetime (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketGameTime, Command 0x1E sub 0x429, C→S: /servertime (FUN_1433b3d00, tunnel channel 1 = world)
    /// and /zonetime (FUN_1433b7350, channel 0 = zone); writer FUN_14338a220 → FUN_14337f8d0 [P]. Layout: <c>{u8 pause,
    /// u8 sync, u8 hour, u8 minute, u8 second, f32 warp, tail}</c> (+0x20 .. +0x24, f32 +0x28). The command fills them
    /// as: hour → {0, 0, hour, 0xFF, 0xFF, 0}; pause → {1, 0, 0xFF, 0xFF, 0xFF, 0}; sync → {0, 1, 0xFF, 0xFF, 0xFF, 0};
    /// warp → {0, 0, 0xFF, 0xFF, 0xFF, n} [P]. +0x23 / +0x24 are never set by the command (minute / second by position
    /// [I]). Read leniently, never throwing (CommandAdminReads): a body that ends before the last field is all <see
    /// cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set, and the admin gate runs before the old failure path
    /// (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.GameTime, Direction.ToServer)]
    public sealed class CommandGameTime : ZoneMessage
    {
        /// <summary>Non-zero: toggle the pause.</summary>
        public byte Pause { get; set; }
        /// <summary>Non-zero: re-sync.</summary>
        public byte Sync { get; set; }
        /// <summary>The hour, 0xFF for none.</summary>
        public byte Hour { get; set; }
        /// <summary>0xFF for none [I].</summary>
        public byte Minute { get; set; }
        /// <summary>0xFF for none [I].</summary>
        public byte Second { get; set; }
        /// <summary>Game seconds per real second; 0 = none.</summary>
        public float Warp { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU8(out byte pause)
                && reader.TryReadU8(out byte sync)
                && reader.TryReadU8(out byte hour)
                && reader.TryReadU8(out byte minute)
                && reader.TryReadU8(out byte second)
                && reader.TryReadF32(out float warp)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Pause = pause;
            Sync = sync;
            Hour = hour;
            Minute = minute;
            Second = second;
            Warp = warp;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU8(Pause);
                writer.WriteU8(Sync);
                writer.WriteU8(Hour);
                writer.WriteU8(Minute);
                writer.WriteU8(Second);
                writer.WriteF32(Warp);
            }
            writer.WriteBytes(Tail);
        }
    }
}

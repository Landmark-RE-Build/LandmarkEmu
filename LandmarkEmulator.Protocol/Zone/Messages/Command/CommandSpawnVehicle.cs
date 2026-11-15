// Command 0x1E sub 0x49C (C→S): the admin /vehicle (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketSpawnVehicle, Command 0x1E sub 0x49C, C→S (command FUN_1433b6030, writer FUN_14338c420 →
    /// FUN_143380400) [P]. Layout: <c>{u32 vehicle, u8 faction, f32 x, f32 y, f32 z, f32 yaw, f32, [u8 auto mount], tail}</c>:
    /// the vehicle id (+0x20), the faction (+0x3C; the command accepts 1-3), the ground under the look-at point (+0x24..),
    /// the camera yaw in radians (+0x30), an f32 (+0x34, 0), auto-mount (+0x38: "1" / "t" / "T"). Read leniently, never
    /// throwing: a body that ends before the f32 at +0x34 is all <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/>
    /// set (the admin gate runs before the old failure path, Game/Operations/AdminCommands.Run); the auto-mount byte is
    /// optional (<see cref="HasAutoMount"/>), as before.
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.SpawnVehicle, Direction.ToServer)]
    public sealed class CommandSpawnVehicle : ZoneMessage
    {
        public uint VehicleId { get; set; }
        public byte Faction { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        /// <summary>The camera yaw in radians.</summary>
        public float Yaw { get; set; }

        /// <summary>The f32 at +0x34 (0 from the command).</summary>
        public float Unknown { get; set; }

        /// <summary>The body held the auto-mount byte.</summary>
        public bool HasAutoMount { get; set; }

        /// <summary>Non-zero: mount at once.</summary>
        public byte AutoMount { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadU32(out uint vehicleId) && reader.TryReadU8(out byte faction) && reader.TryReadF32(out float x)
                && reader.TryReadF32(out float y) && reader.TryReadF32(out float z) && reader.TryReadF32(out float yaw)
                && reader.TryReadF32(out float unknown)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            VehicleId = vehicleId;
            Faction = faction;
            X = x;
            Y = y;
            Z = z;
            Yaw = yaw;
            Unknown = unknown;
            HasAutoMount = reader.TryReadU8(out byte autoMount);
            AutoMount = autoMount;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(VehicleId);
                writer.WriteU8(Faction);
                writer.WriteF32(X);
                writer.WriteF32(Y);
                writer.WriteF32(Z);
                writer.WriteF32(Yaw);
                writer.WriteF32(Unknown);
                if (HasAutoMount)
                    writer.WriteU8(AutoMount);
            }
            writer.WriteBytes(Tail);
        }
    }
}

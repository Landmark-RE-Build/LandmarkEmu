// Command 0x1E sub 0x4DA (C→S): the admin grief commands (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.Items.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GriefAdmin, Command 0x1E sub 0x4DA (the id table's GriefBase; handler group "Grief"), C→S (0.695 FUN_142ee2280 /
    /// FUN_142ee21f0, base writer FUN_142ee04e0) [P]. Layout: <c>{u32 state (1), u32 type, [u32 value], tail}</c>: type 1
    /// SetDamageLevel {u32}, 2 SetGriefLevel {u32}, 3 ResetGrief (no value). Read leniently, never throwing: a body that ends
    /// before its type's last field is all <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set
    /// (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.GriefBase, Direction.ToServer)]
    public sealed class CommandGriefBase : ZoneMessage
    {
        /// <summary>The u32 before the type (1 from the client); never used.</summary>
        public uint State { get; set; }

        /// <summary>1 SetDamageLevel, 2 SetGriefLevel, 3 ResetGrief.</summary>
        public uint Type { get; set; }

        /// <summary>The level (types 1 and 2).</summary>
        public uint Value { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        private static bool HasValue(uint type) => type is 1 or 2;

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            uint value = 0;
            if (!(reader.TryReadU32(out uint state) && reader.TryReadU32(out uint type) && (!HasValue(type) || reader.TryReadU32(out value))))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            State = state;
            Type = type;
            Value = value;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(State);
                writer.WriteU32(Type);
                if (HasValue(Type))
                    writer.WriteU32(Value);
            }
            writer.WriteBytes(Tail);
        }
    }
}

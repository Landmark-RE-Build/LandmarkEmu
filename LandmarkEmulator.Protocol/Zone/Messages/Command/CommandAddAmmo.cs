// Command 0x1E sub 0x499 (C→S): the admin /ammo (rewrite Phase 5, lane L13; Game/Operations/AdminCommands.cs read it by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AdminCommandPacketAddAmmo, Command 0x1E sub 0x499, C→S (command FUN_1433a3170, writer FUN_143389300 →
    /// FUN_14337f410) [P]. Layout: <c>{str name, u64 target, u32 count, u32 ammo slot, u32 equipment slot, tail}</c>:
    /// the name at +0x20 (StringFixed&lt;32&gt;; the "addto" name, else empty), the target at +0x60 (the admin target /
    /// parsed guid, else the invalid guid), the count at +0x68, the ammo slot at +0x6C (-1 by default), the equipment
    /// slot at +0x70. Read leniently, never throwing (CommandAdminReads): a body that ends before the last field is all
    /// <see cref="Tail"/>, with <see cref="ZoneMessage.Truncated"/> set, and the admin gate runs before the old failure
    /// path (Game/Operations/AdminCommands.Run).
    /// </summary>
    [ZoneMessage(ZoneBase.Command, CommandSub.AddAmmo, Direction.ToServer)]
    public sealed class CommandAddAmmo : ZoneMessage
    {
        /// <summary>The "addto" name, else empty.</summary>
        public string Name { get; set; } = "";
        /// <summary>The target's guid, or the client's no-guid value.</summary>
        public ulong Target { get; set; }
        public uint Count { get; set; }
        /// <summary>-1 (0xFFFFFFFF) by default.</summary>
        public uint AmmoSlot { get; set; }
        public uint EquipmentSlot { get; set; }

        /// <summary>The rest of the body (bytes the server never read); the whole body when it ended early.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            uint start = reader.BytesRemaining;
            if (!(reader.TryReadStr(out string name)
                && reader.TryReadU64(out ulong target)
                && reader.TryReadU32(out uint count)
                && reader.TryReadU32(out uint ammoSlot)
                && reader.TryReadU32(out uint equipmentSlot)))
            {
                Truncated = true;
                Tail = CommandAdminReads.Rewind(reader, start);
                return;
            }
            Name = name;
            Target = target;
            Count = count;
            AmmoSlot = ammoSlot;
            EquipmentSlot = equipmentSlot;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteStr(Name);
                writer.WriteU64(Target);
                writer.WriteU32(Count);
                writer.WriteU32(AmmoSlot);
                writer.WriteU32(EquipmentSlot);
            }
            writer.WriteBytes(Tail);
        }
    }
}

// WorldEditingBase 0x10C sub 0 (S→C as the server sends it): a builder's cursor goes away for a viewer (rewrite Phase 4
// lane L7; Game/Construction/WorldEditing built these bytes by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// WorldEditingClearPacket, 0x10C sub 0 (u32 sub) [P]. Layout: <c>{u32 time, u8 flag, u64 builder guid}</c>. The
    /// client sends it when its own cursor goes away (FUN_142fe6140); the receiver (ClientWorldEditingEffectManager,
    /// FUN_142fe11b0) removes everything shown for the guid when the flag is 0, only the selection when it is 1. The
    /// server sends flag 0 for a builder a viewer no longer sees (out of range, or the builder left).
    /// </summary>
    [ZoneMessage(ZoneBase.WorldEditing, WorldEditingSub.Clear, Direction.ToClient)]
    public sealed class WorldEditingClear : ZoneMessage
    {
        /// <summary>Flag 0: remove everything shown for the guid.</summary>
        public const byte All = 0;

        /// <summary>
        /// The u32 every 0x10C packet carries after its sub (FUN_142c38cc0's id; the client fills it with its synced
        /// clock). No server-to-client reader is known to use it; the server copies the builder's own value from the
        /// builder's last cursor packet.
        /// </summary>
        public uint Time { get; set; }
        /// <summary>0 = everything for the guid (<see cref="All"/>), 1 = only the selection.</summary>
        public byte Flag { get; set; }
        /// <summary>The builder whose cursor goes away (the character guid).</summary>
        public ulong Guid { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Time = reader.ReadU32();
            Flag = reader.ReadU8();
            Guid = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Time);
            writer.WriteU8(Flag);
            writer.WriteU64(Guid);
        }
    }
}

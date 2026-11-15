// One friend on the map in FriendBase 0x4D sub 5 (rewrite Phase 4, lane L1a; a record of this family only).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One entry of <see cref="FriendUpdatePositions"/> (0.695 entry readers FUN_14353cb80 + FUN_14353bba0) [P]:
    /// <c>{u64 guid, str name, bool hidden, then only when not hidden: f32 x, f32 y, f32 z}</c>.
    /// </summary>
    public sealed class FriendPosition : IZoneRecord
    {
        /// <summary>The smallest entry on the wire: a hidden friend with an empty name.</summary>
        public const uint MinimumSize = 13;

        public ulong Guid { get; set; }
        public string Name { get; set; } = "";
        /// <summary>No marker (the friend is on another landscape); the position is then not on the wire.</summary>
        public bool Hidden { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        public void Read(GamePacketReader reader)
        {
            Guid = reader.ReadU64();
            Name = reader.ReadStr();
            Hidden = reader.ReadBool();
            if (!Hidden)
            {
                X = reader.ReadF32();
                Y = reader.ReadF32();
                Z = reader.ReadF32();
            }
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Guid);
            writer.WriteStr(Name);
            writer.WriteBool(Hidden);
            if (!Hidden)
            {
                writer.WriteF32(X);
                writer.WriteF32(Y);
                writer.WriteF32(Z);
            }
        }
    }
}

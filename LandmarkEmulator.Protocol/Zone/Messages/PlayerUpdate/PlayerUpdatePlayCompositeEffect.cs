// PlayerUpdate 0x26 sub 0xB (S→C): play a composite effect on a character or at a place (rewrite Phase 4 lane L9;
// written by hand in Game/Combat/HitEffects.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayCompositeEffect, PlayerUpdate 0x26 sub 0xB, S→C (docs/protocol.md 4.1) [P]. Layout: <c>{u8 target type, target,
    /// u64 instance, u32 effect, u32 delay ms, u32 duration ms (0 = the effect's own length), bool, bool, bool}</c>. The
    /// target is <c>{vec4 offset, u64 guid}</c> for type 1 TargetCharacterGuid and <c>{vec4 offset, vec4 position, vec4
    /// rotation}</c> for type 2 TargetLocation (reader FUN_142b6a1b0). Other target types are not decoded: everything
    /// after the type is kept in <see cref="Tail"/>. The three bools are not decoded; the server sends true, true, false
    /// (Game/Combat/HitEffects: a hit's impact, an effect on a character, one at a place).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.PlayCompositeEffect, Direction.ToClient)]
    public sealed class PlayerUpdatePlayCompositeEffect : ZoneMessage
    {
        /// <summary>Target type 1: on a character.</summary>
        public const byte TargetCharacterGuid = 1;

        /// <summary>Target type 2: at a place.</summary>
        public const byte TargetLocation = 2;

        public byte TargetType { get; set; } = TargetCharacterGuid;
        public Vector4 Offset { get; set; }

        /// <summary>Type 1: the character.</summary>
        public ulong Target { get; set; }

        /// <summary>Type 2: the place (w 1).</summary>
        public Vector4 Position { get; set; }

        /// <summary>Type 2: the rotation (a quaternion; identity 0, 0, 0, 1).</summary>
        public Vector4 Rotation { get; set; }

        public ulong Instance { get; set; }
        public uint Effect { get; set; }
        public uint DelayMs { get; set; }
        public uint DurationMs { get; set; }

        /// <summary>Not decoded; the server sends true.</summary>
        public bool Unknown1 { get; set; } = true;

        /// <summary>Not decoded; the server sends true.</summary>
        public bool Unknown2 { get; set; } = true;

        /// <summary>Not decoded; the server sends false.</summary>
        public bool Unknown3 { get; set; }

        /// <summary>For a target type other than 1 and 2: every byte after the type.</summary>
        public byte[] Tail { get; set; }

        public override void Read(GamePacketReader reader)
        {
            TargetType = reader.ReadU8();
            if (TargetType != TargetCharacterGuid && TargetType != TargetLocation)
            {
                Tail = reader.ReadToEnd();
                return;
            }
            Offset = ReadVector4(reader);
            if (TargetType == TargetCharacterGuid)
                Target = reader.ReadU64();
            else
            {
                Position = ReadVector4(reader);
                Rotation = ReadVector4(reader);
            }
            Instance = reader.ReadU64();
            Effect = reader.ReadU32();
            DelayMs = reader.ReadU32();
            DurationMs = reader.ReadU32();
            Unknown1 = reader.ReadBool();
            Unknown2 = reader.ReadBool();
            Unknown3 = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU8(TargetType);
            if (TargetType != TargetCharacterGuid && TargetType != TargetLocation)
            {
                writer.WriteBytes(Tail ?? Array.Empty<byte>());
                return;
            }
            WriteVector4(writer, Offset);
            if (TargetType == TargetCharacterGuid)
                writer.WriteU64(Target);
            else
            {
                WriteVector4(writer, Position);
                WriteVector4(writer, Rotation);
            }
            writer.WriteU64(Instance);
            writer.WriteU32(Effect);
            writer.WriteU32(DelayMs);
            writer.WriteU32(DurationMs);
            writer.WriteBool(Unknown1);
            writer.WriteBool(Unknown2);
            writer.WriteBool(Unknown3);
        }

        private static Vector4 ReadVector4(GamePacketReader reader)
            => new(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());

        private static void WriteVector4(GamePacketWriter writer, Vector4 value)
        {
            writer.WriteF32(value.X);
            writer.WriteF32(value.Y);
            writer.WriteF32(value.Z);
            writer.WriteF32(value.W);
        }
    }
}

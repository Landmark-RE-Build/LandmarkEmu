// WorldEditingBase 0x10C sub 8 (S→C): a composite effect played once over an area, e.g. a Linking Area destroyed or
// healed (rewrite Phase 4 lane L7; Game/Construction/VoxelDestruction built these bytes by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// WorldEditingPlayEffectPacket, 0x10C sub 8 (u32 sub), S→C [P] (0.695 reader FUN_14307c4d0). Layout:
    /// <c>{u32 time, u32 composite effect id, vec4 min, vec4 max}</c> (local metres, w = 1), 36 bytes after the sub. The
    /// client plays the composite once at the box centre ((min + max) / 2), unscaled, unless the viewer turned off "Show
    /// Previews of Others' Build Actions" (UserOptions DemoModeOthers, dispatcher gate +0x153b).
    /// </summary>
    [ZoneMessage(ZoneBase.WorldEditing, WorldEditingSub.PlayEffect, Direction.ToClient)]
    public sealed class WorldEditingPlayEffect : ZoneMessage
    {
        /// <summary>
        /// The u32 every 0x10C packet carries after its sub (the client fills it with its synced clock in its own 0x10C
        /// packets); no server-to-client reader uses it. The server sends its game clock in milliseconds (low 32 bits).
        /// </summary>
        public uint Time { get; set; }
        /// <summary>The composite effect (ActorCompositeEffectDefinitions id).</summary>
        public uint Effect { get; set; }
        public Vector4 Min { get; set; }
        public Vector4 Max { get; set; }

        /// <summary>The effect over the box <paramref name="min"/> .. <paramref name="max"/> (w = 1).</summary>
        public static WorldEditingPlayEffect Of(uint time, uint effect, Vector3 min, Vector3 max) => new()
        {
            Time = time,
            Effect = effect,
            Min = new Vector4(min, 1f),
            Max = new Vector4(max, 1f),
        };

        public override void Read(GamePacketReader reader)
        {
            Time = reader.ReadU32();
            Effect = reader.ReadU32();
            Min = ReadVector(reader);
            Max = ReadVector(reader);
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Time);
            writer.WriteU32(Effect);
            WriteVector(writer, Min);
            WriteVector(writer, Max);
        }

        private static Vector4 ReadVector(GamePacketReader reader)
            => new(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());

        private static void WriteVector(GamePacketWriter writer, Vector4 v)
        {
            writer.WriteF32(v.X);
            writer.WriteF32(v.Y);
            writer.WriteF32(v.Z);
            writer.WriteF32(v.W);
        }
    }
}

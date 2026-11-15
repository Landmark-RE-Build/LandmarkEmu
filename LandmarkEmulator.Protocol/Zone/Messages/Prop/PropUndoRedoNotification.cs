// PropBase 0xED sub 0x10 (S→C): undo / redo of a prop move (Phase 4 lane L3; written by hand in
// Game/Fixtures/Props.Create.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// UndoRedoNotification, PropBase 0xED sub 0x10 (u8), S→C (reader FUN_142f09990, handler FUN_142f1c880) [P].
    /// Layout: <c>{u64 player, u64 prop, vec4 position, vec4 rotation, vec4 scale, u32}</c>, the u32 passed to the prop
    /// tool's observers (FUN_142f1aaa0). The player's client moves its copy and any open gizmo; others get the move like
    /// any other once it settles.
    /// </summary>
    [ZoneMessage(ZoneBase.Prop, PropSub.UndoRedoNotification, Direction.ToClient)]
    public sealed class PropUndoRedoNotification : ZoneMessage
    {
        public ulong Player { get; set; }
        public ulong Prop { get; set; }
        public Vector4 Position { get; set; }
        public Vector4 Rotation { get; set; }
        public Vector4 Scale { get; set; }
        /// <summary>The u32 handed to the prop tool's observers; the server sends 0 [?].</summary>
        public uint Unknown { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Player = reader.ReadU64();
            Prop = reader.ReadU64();
            Position = ReadVector(reader);
            Rotation = ReadVector(reader);
            Scale = ReadVector(reader);
            Unknown = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Player);
            writer.WriteU64(Prop);
            writer.Write(Position);
            writer.Write(Rotation);
            writer.Write(Scale);
            writer.WriteU32(Unknown);
        }

        private static Vector4 ReadVector(GamePacketReader reader)
            => new(reader.ReadF32(), reader.ReadF32(), reader.ReadF32(), reader.ReadF32());
    }
}

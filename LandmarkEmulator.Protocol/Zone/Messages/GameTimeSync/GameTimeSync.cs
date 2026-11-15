// GameTimeSync 0x37 (no sub, both ways in one layout): the time of day (rewrite Phase 5 wave D1, lane L12; a
// legacy-form model on the GameTimeSync opcode before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// GameTimeSync 0x37 {timestamp, f32 cycle speed, bool}. The client sets its time of day from the timestamp's UTC
    /// hours/minutes/seconds and advances it at the cycle speed (Game.World.WorldClock). The client also sends it (C→S) to ask.
    /// </summary>
    [ZoneMessage(ZoneBase.GameTimeSync, Direction.Both)]
    public sealed class GameTimeSync : ZoneMessage
    {
        public double Time { get; set; }
        public float CycleSpeed { get; set; }
        /// <summary>
        /// Stops the client's clock while set: the handler FUN_1431dace0 copies it to ClientGameTimeManager +0xc0, and the
        /// time manager's update (FUN_143d934e0, FUN_143d92f90) does not advance the time of day while it is set [P]. The
        /// server never stops time (false).
        /// </summary>
        public bool Paused { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Time = reader.ReadF64();
            CycleSpeed = reader.ReadF32();
            Paused = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteF64(Time);
            writer.WriteF32(CycleSpeed);
            writer.WriteBool(Paused);
        }
    }
}

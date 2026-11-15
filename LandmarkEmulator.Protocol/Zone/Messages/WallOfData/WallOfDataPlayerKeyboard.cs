// WallOfData 0xCE sub 2 (C->S): the client's key counters (rewrite Phase 5 wave D1, lane L12; Game/Operations/Telemetry.cs
// keeps them as hex).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// WallOfDataBasePacket::cPlayerKeyboard, 0xCE sub 2, C→S (0.695 writer FUN_142c459d0): key counters, not decoded
    /// (<see cref="Body"/>, kept whole). No reply. Recorded by the telemetry intercept before any model is read
    /// (Network/Handlers/Core/TelemetryHandler, the BeforeModel stage; Game.Operations.Telemetry), so this model and
    /// its handler are not reached while the family is in Telemetry.IsTelemetry (docs/packets/recipe.md "Telemetry
    /// families").
    /// </summary>
    [ZoneMessage(ZoneBase.WallOfData, WallOfDataSub.PlayerKeyboard, Direction.ToServer)]
    public sealed class WallOfDataPlayerKeyboard : ZoneMessage
    {
        /// <summary>The whole body (not decoded).</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Body = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteBytes(Body);
        }
    }
}

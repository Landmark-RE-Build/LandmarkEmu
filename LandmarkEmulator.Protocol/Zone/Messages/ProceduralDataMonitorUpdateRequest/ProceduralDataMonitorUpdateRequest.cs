// ProceduralDataMonitorUpdateRequest 0x109 (C→S, no sub): the admin monitor's page 28 asks for an update (rewrite Phase
// 4 lane L12, the per-family recipe in docs/packets/recipe.md; the legacy IReadable model before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// ProceduralDataMonitorPacketUpdateRequest, family 0x109 without a sub, client → server (client admin monitor page
    /// 28): the bare u16 opcode, no body, sent by the page's update FUN_143171e20 (0.695 FUN_14321c840) every 5 s while
    /// page 28 is the current monitor page, on the Zone channel. Answered for admins by Game.Operations.AdminMonitor with
    /// <see cref="ProceduralDataMonitorUpdateResponse"/> 0x10A.
    /// <para>The body is kept whole (<see cref="Body"/>), as the server always read it.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.ProceduralDataMonitorUpdateRequest, Direction.ToServer)]
    public sealed class ProceduralDataMonitorUpdateRequest : ZoneMessage
    {
        /// <summary>The whole body (not decoded).</summary>
        public byte[] Body { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader) => Body = reader.ReadToEnd();

        public override void Write(GamePacketWriter writer) => writer.WriteBytes(Body);
    }
}

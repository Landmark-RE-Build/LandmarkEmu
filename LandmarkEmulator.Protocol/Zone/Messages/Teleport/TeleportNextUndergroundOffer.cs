// TeleportBase 0xFC sub 0x0C (S->C): the Lost Crystal's "Eureka!" dialog (rewrite Phase 4 lane L11; written by hand
// in Game/World/Outposts.Trips.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// NextUndergroundOffer, TeleportBase 0xFC sub 0x0C, S→C. Layout: <c>{u64 token}</c>: the client's "Eureka!" dialog
    /// with the trip button, after a used Lost Crystal; accepting sends <see cref="TeleportNextUndergroundReply"/> with the
    /// same token (F9). The offer carries no destination (audit fact 4): the server picks the cavern
    /// (Game/World/Outposts.Trips).
    /// </summary>
    [ZoneMessage(ZoneBase.Teleport, TeleportSub.NextUndergroundOffer, Direction.ToClient)]
    public sealed class TeleportNextUndergroundOffer : ZoneMessage
    {
        /// <summary>The offer's token (random, never 0).</summary>
        public ulong Token { get; set; }

        public override void Read(GamePacketReader reader) => Token = reader.ReadU64();

        public override void Write(GamePacketWriter writer) => writer.WriteU64(Token);
    }
}

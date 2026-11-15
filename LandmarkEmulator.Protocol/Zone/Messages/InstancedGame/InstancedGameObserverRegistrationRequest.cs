// InstancedGame 0x10D sub 0x16 (C→S): watch a game or stop watching (rewrite Phase 4 lane L6; read by hand in
// Game/Games/InstancedGames.Players.cs until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameObserverRegistrationPacket, 0x10D sub 0x16 (0.589 0x15), C→S [P] (the 0.695 client's writer).
    /// Layout: <c>{u32 echo, u64 game, u32 flag}</c>: flag 1 = watch the game (0 = the site's game), else stop watching.
    /// Answered with <see cref="InstancedGameObserverRegistration"/>, which echoes the first u32. Lenient, as the old code
    /// was: a body shorter than 16 bytes is not a registration (it was logged as an unknown sub); then
    /// <see cref="ZoneMessage.Truncated"/> is set and the whole body is <see cref="Tail"/>. Bytes after the 16 are
    /// <see cref="Tail"/> too.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.ObserverRegistration, Direction.ToServer)]
    public sealed class InstancedGameObserverRegistrationRequest : ZoneMessage
    {
        public uint Echo { get; set; }
        public ulong Game { get; set; }
        public uint Flag { get; set; }
        /// <summary>Bytes after the fields, or the whole body when it is shorter than 16 (kept, not used).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            if (reader.BytesRemaining < 16)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Echo = reader.ReadU32();
            Game = reader.ReadU64();
            Flag = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            if (!Truncated)
            {
                writer.WriteU32(Echo);
                writer.WriteU64(Game);
                writer.WriteU32(Flag);
            }
            writer.WriteBytes(Tail);
        }
    }
}

// InstancedGame 0x10D sub 0xF (C→S): the game settings' Apply or Reset (rewrite Phase 4 lane L6; read by hand in
// Game/Games/InstancedGames.Editor.cs until then).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// InstancedGameSetConfigurationRequestPacket, 0x10D sub 0xF (0.589 0xE), C→S [P] (writer FUN_1434d6620; §B7: the
    /// same shapes as the response). Layout: <c>{u64 game, <see cref="InstancedGameConfiguration"/>, u32 n ×
    /// <see cref="InstancedGameTrigger"/>, u8 reset}</c>. Each list is read to at most 64 items, as the old reader did.
    /// Strict up to the triggers (the old reader threw on a shorter body); the reset byte is read only when one is
    /// left (else <see cref="ResetTruncated"/>), anything after it is <see cref="Tail"/>.
    /// </summary>
    [ZoneMessage(ZoneBase.InstancedGame, InstancedGameSub.SetConfigurationRequest, Direction.ToServer)]
    public sealed class InstancedGameSetConfigurationRequest : ZoneMessage
    {
        /// <summary>The most items of one list the server reads.</summary>
        public const uint ListCap = 64;

        public ulong Game { get; set; }
        public InstancedGameConfiguration Configuration { get; set; } = new();
        public List<InstancedGameTrigger> Triggers { get; set; } = new();
        /// <summary>The u8 as sent: not 0 = reset every setting to its default.</summary>
        public byte ResetFlag { get; set; }
        public bool Reset => !ResetTruncated && ResetFlag != 0;
        /// <summary>True when the body ended before the reset byte.</summary>
        public bool ResetTruncated { get; set; }
        /// <summary>Bytes after the reset byte (kept, not used).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Game = reader.ReadU64();
            var configuration = new InstancedGameConfiguration();
            configuration.Read(reader, ListCap);
            Configuration = configuration;
            Triggers = InstancedGameLists.Read(reader, ListCap, r =>
            {
                var trigger = new InstancedGameTrigger();
                trigger.Read(r, ListCap);
                return trigger;
            });
            ResetTruncated = !reader.TryReadU8(out byte reset);
            ResetFlag = reset;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Game);
            writer.WriteRecord(Configuration);
            writer.WriteRecords(Triggers);
            if (!ResetTruncated)
                writer.WriteU8(ResetFlag);
            writer.WriteBytes(Tail);
        }
    }
}

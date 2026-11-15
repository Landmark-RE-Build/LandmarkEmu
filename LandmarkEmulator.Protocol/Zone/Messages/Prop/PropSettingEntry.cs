// A plain setting of PropBase 0xED sub 0x1C EditSettingsReply (Phase 4 lane L3).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// A plain setting of <see cref="PropEditSettingsReply"/> [P]: <c>{i32 key hash, PropSettingRecord}</c>. The key hash
    /// is the client's one-at-a-time hash of the key string (FUN_142f18330, PropSettings.KeyHash).
    /// </summary>
    public sealed class PropSettingEntry : IZoneRecord
    {
        public const uint MinimumSize = 4 + PropSettingRecord.MinimumSize;

        public int KeyHash { get; set; }
        public PropSettingRecord Record { get; set; } = new();

        public void Read(GamePacketReader reader)
        {
            KeyHash = reader.ReadI32();
            Record = reader.ReadRecord<PropSettingRecord>();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteI32(KeyHash);
            writer.WriteRecord(Record);
        }
    }
}

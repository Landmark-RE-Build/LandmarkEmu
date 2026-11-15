// A followed Player Studio creator in the InGamePurchase 0x45 AccountStore (rewrite Phase 4 lane L8; a record of this
// family only, so it lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One following of <see cref="InGamePurchaseAccountStore"/> (0.695 FUN_1432333c0) [P]: <c>{u64 creator id, str
    /// name}</c>. The creator id is a product owner's character guid on this server [I].
    /// </summary>
    public sealed class CommerceFollowing : IZoneRecord
    {
        /// <summary>The smallest following on the wire (an empty name).</summary>
        public const uint MinimumSize = 8 + 4;

        public ulong Creator { get; set; }
        public string Name { get; set; } = "";

        public void Read(GamePacketReader reader)
        {
            Creator = reader.ReadU64();
            Name = reader.ReadStr();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Creator);
            writer.WriteStr(Name);
        }
    }
}

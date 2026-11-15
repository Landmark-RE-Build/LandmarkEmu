// An undecoded {str, u64} entry of the InGamePurchase 0x45 AccountStore (rewrite Phase 4 lane L8; a record of this family
// only, so it lives next to its messages).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// One entry of the {str, u64} list of <see cref="InGamePurchaseAccountStore"/> (FUN_143181d00) [?]: what it holds
    /// is not traced; the server always sends the list empty.
    /// </summary>
    public sealed class CommerceAccountStoreEntry : IZoneRecord
    {
        /// <summary>The smallest entry on the wire (an empty string).</summary>
        public const uint MinimumSize = 4 + 8;

        public string Unknown0 { get; set; } = "";
        public ulong Unknown1 { get; set; }

        public void Read(GamePacketReader reader)
        {
            Unknown0 = reader.ReadStr();
            Unknown1 = reader.ReadU64();
        }

        public void Write(GamePacketWriter writer)
        {
            writer.WriteStr(Unknown0);
            writer.WriteU64(Unknown1);
        }
    }
}

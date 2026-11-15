// InGamePurchaseBase 0x45 sub 0x1B (S→C): the commerce account (rewrite Phase 4 lane L8; written by hand in
// Game/Economy/Commerce.Requests.cs and the commerce service's ClientPackets before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// AcccountInfoResponse (the id table's spelling), 0x45 sub 0x1B, S→C [P] (handler FUN_1431a67b0). Layout:
    /// <c>{u32 result, str country, str currency, bool zip code on file, str}</c>. Player Studio creation needs the
    /// account to be in the US with a zip code on file (FUN_1431b4c10; otherwise status 0x14 CommerceNoZipCode and the
    /// client opens the live payout web page), so this server always answers 1, "US", "USD", true, "" (the defaults
    /// here: one mapping for the world and the commerce service). The answer to AcccountInfoRequest 0x1A.
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseSub.IdAcccountInfoResponse, Direction.ToClient)]
    public sealed class InGamePurchaseAccountInfoResponse : ZoneMessage
    {
        /// <summary>1 = ok.</summary>
        public uint Result { get; set; } = 1;

        /// <summary>The account's country: Player Studio sellers had to be US accounts.</summary>
        public string Country { get; set; } = "US";

        public string Currency { get; set; } = "USD";

        public bool ZipCodeOnFile { get; set; } = true;

        /// <summary>The last string [?]; the server always sent "".</summary>
        public string Unknown0 { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Result = reader.ReadU32();
            Country = reader.ReadStr();
            Currency = reader.ReadStr();
            ZipCodeOnFile = reader.ReadBool();
            Unknown0 = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Result);
            writer.WriteStr(Country);
            writer.WriteStr(Currency);
            writer.WriteBool(ZipCodeOnFile);
            writer.WriteStr(Unknown0);
        }
    }
}

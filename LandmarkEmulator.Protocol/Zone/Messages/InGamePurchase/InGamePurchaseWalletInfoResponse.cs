// InGamePurchaseBase 0x45 sub 0x0C (S→C): the client's wallet (rewrite Phase 4 lane L8; written by hand in
// Game/Economy/Commerce.Wallet.cs and the commerce service's ClientPackets before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// WalletInfoResponse, 0x45 sub 0x0C, S→C [P] (0.589 reader FUN_143185620 / handler FUN_1431adaf0; 0.695 handler
    /// FUN_143258ad0 with the wallet reader FUN_1432300e0, same layout). Layout: <c>{u32 result, u8, u32 balance, u32,
    /// str, str, u8 zip code on file}</c>. Only result 1 stores the wallet. The handler stores the first u32 as the
    /// balance (FUN_143a3bb70, when ≥ 0), the second at wallet +0x5c (FUN_143a3bb90, when &gt; 0), the first string at +8
    /// (FUN_143a3bb80) and the last u8 as "zip code on file" (FUN_143a3bba0: with it a US account may create Player
    /// Studio products, FUN_1431b4c10); then Lua GameEvents:OnWalletInfo(ok, balance) and the balance as the
    /// Character.Currencies row ItemID -1 "DBC" (the inventory's Daybreak Cash counter). The client compares this balance
    /// with the Player Studio listing fee before it submits a product (FUN_143262c00 → status 0x10). Sent by the world
    /// (Game/Economy/Commerce.SendWalletInfo: the player's Lumens while the fee is charged, else 0) and by the commerce
    /// service (an empty wallet, kept for a zone that hands the request on).
    /// </summary>
    [ZoneMessage(ZoneBase.InGamePurchase, InGamePurchaseSub.IdWalletInfoResponse, Direction.ToClient)]
    public sealed class InGamePurchaseWalletInfoResponse : ZoneMessage
    {
        /// <summary>1 = ok: only then does the client store the wallet.</summary>
        public uint Result { get; set; } = 1;

        /// <summary>The u8 the client stores at wallet +0x59 [?]; the server always sent 0.</summary>
        public byte Unknown0 { get; set; }

        /// <summary>The balance (wallet +0x50; the client's Daybreak Cash counter).</summary>
        public uint Balance { get; set; }

        /// <summary>The u32 at wallet +0x54 (stored at +0x5c when &gt; 0) [?]; the server always sent 0.</summary>
        public uint Unknown1 { get; set; }

        /// <summary>The string at wallet +0 (stored at +8) [?]; the server always sent "".</summary>
        public string Unknown2 { get; set; } = "";

        /// <summary>The string at wallet +0x28 [?]; the server always sent "".</summary>
        public string Unknown3 { get; set; } = "";

        /// <summary>The u8 at wallet +0x58: a zip code is on file (1 on this server).</summary>
        public byte ZipCodeOnFile { get; set; } = 1;

        public override void Read(GamePacketReader reader)
        {
            Result = reader.ReadU32();
            Unknown0 = reader.ReadU8();
            Balance = reader.ReadU32();
            Unknown1 = reader.ReadU32();
            Unknown2 = reader.ReadStr();
            Unknown3 = reader.ReadStr();
            ZipCodeOnFile = reader.ReadU8();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Result);
            writer.WriteU8(Unknown0);
            writer.WriteU32(Balance);
            writer.WriteU32(Unknown1);
            writer.WriteStr(Unknown2);
            writer.WriteStr(Unknown3);
            writer.WriteU8(ZipCodeOnFile);
        }
    }
}

// ClientUpdate 0x29 sub 0x13 (S→C): the player's coin count (rewrite Phase 4 lane L9; its site, Player.ChangeCoins in
// Game/Entities/Player.Items.cs, sends it since step W3.6, which replaced the bytes it queued with the opcode).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// CoinCount, ClientUpdate 0x29 sub 0x13, S→C [P]. Layout: <c>{u32 coins}</c>. The client stores it in the player data
    /// (+0x72a38; Lua Player.GetPlayerCoinCount). Sent after every coin change (Player.ChangeCoins), with the count the
    /// inventory then holds.
    /// </summary>
    [ZoneMessage(ZoneBase.ClientUpdate, ClientUpdateSub.CoinCount, Direction.ToClient)]
    public sealed class ClientUpdateCoinCount : ZoneMessage
    {
        public uint Coins { get; set; }

        public override void Read(GamePacketReader reader) => Coins = reader.ReadU32();

        public override void Write(GamePacketWriter writer) => writer.WriteU32(Coins);
    }
}

// PlayerUpdate 0x26 sub 0x57 (S→C): AFK, a player's away state (rewrite Phase 4 lane L10, the per-family recipe in
// docs/packets/recipe.md; written by hand in Game/Sessions/Afk.cs before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerUpdatePacketAFK, PlayerUpdate 0x26 sub 0x57, S→C (0.589 reader FUN_142b8c990; 0.695 only adds the u32 sub
    /// header) [P]: <c>{u64 player, bool afk}</c>. Tells the landscape a player typed /afk (or came back), and a viewer who
    /// meets an away player later (Game.Sessions.Afk).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.AFK, Direction.ToClient)]
    public sealed class PlayerUpdateAFK : ZoneMessage
    {
        public ulong Player { get; set; }
        /// <summary>True: away; false: back.</summary>
        public bool Afk { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Player = reader.ReadU64();
            Afk = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU64(Player);
            writer.WriteBool(Afk);
        }
    }
}

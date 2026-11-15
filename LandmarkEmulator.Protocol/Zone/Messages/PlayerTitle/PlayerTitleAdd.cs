// PlayerTitleBase 0x94 sub 1 (S→C): one title for the client's title list (rewrite Phase 4 lane L4; the layout
// Game/Progression/Titles.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// PlayerTitleAdd, 0x94 sub 1, S→C (client handler FUN_142e89bd0). Layout: <c>{title}</c> (<see
    /// cref="PlayerTitleEntry"/> {u32 id, u32 type, u32 name text}): adds one title to the player's title list. The
    /// server sends it when a title item is used for the first time (Game/Progression/Titles.TryUseItem). [?] The
    /// client's sub table lists PlayerTitleBase sub 3 S→C and not sub 1; the server has always sent the Add as sub 1
    /// (an open lead: which sub the client's Add handler reads, so whether a new title shows before a relog). The owner
    /// row is the server's (tools/refactor/packet-owners.d/L4.tsv).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerTitle, PlayerTitleSub.Add, Direction.ToClient)]
    public sealed class PlayerTitleAdd : ZoneMessage
    {
        public PlayerTitleEntry Title { get; set; } = new();

        public override void Read(GamePacketReader reader)
        {
            Title = reader.ReadRecord<PlayerTitleEntry>();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecord(Title);
        }
    }
}

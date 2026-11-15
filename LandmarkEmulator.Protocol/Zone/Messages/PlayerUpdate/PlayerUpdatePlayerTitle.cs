// PlayerUpdate 0x26 sub 0x1C PlayerTitle (S→C): the title shown on a player (rewrite Phase 4 lane L4; the layout
// Game/Progression/Titles.cs wrote by hand).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// cPlayerUpdatePacketIdPlayerTitle, PlayerUpdate 0x26 sub 0x1C, S→C (0.695 dispatcher case 0x1B = sub - 1, reader
    /// FUN_142c2a390, handler FUN_142e26600) [P]. Layout: <c>{PlayerTitleEntry title, u64 player guid}</c>: the title is
    /// read into +0x20 (FUN_142c25e20), the guid into +0x18, last; the client looks the player up by it and, for its own
    /// player, also marks the title selected. An empty title (all 0) shows none. Until 2026-10-17 the server wrote the
    /// guid first, so titles over other players never changed (audit-wire-a.md M2).
    /// Sent to everyone in the landscape when a player selects a title, and to a new viewer of a player who shows one
    /// (Game/Progression/Titles, Game/Sessions/PlayerManager).
    /// </summary>
    [ZoneMessage(ZoneBase.PlayerUpdate, PlayerUpdateSub.PlayerTitle, Direction.ToClient)]
    public sealed class PlayerUpdatePlayerTitle : ZoneMessage
    {
        public PlayerTitleEntry Title { get; set; } = new();
        public ulong Guid { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Title = reader.ReadRecord<PlayerTitleEntry>();
            Guid = reader.ReadU64();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteRecord(Title);
            writer.WriteU64(Guid);
        }
    }
}

// EncounterBase 0x2C sub 0x78 (S→C): a chat line about a participant (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Encounters.cs and the world channel's EncounterBroker before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EncounterParticipantMessage, 0x2C sub 0x78, S→C [P]: the client prints the text with the player's name as
    /// "invited_player" (FUN_142cf1ee0) in the system channel. Layout: <c>{header, u32 text id, u64 player, str name}</c>.
    /// <para>Every EncounterBase packet starts <c>{u32 pending id, u32 encounter id}</c> after the u16 sub: the client finds
    /// its pending encounter by the pending id (manager +0x3e0c; FUN_143268a70 / FUN_143261290) and keeps the encounter id
    /// (game +0x32f28), echoing both in its requests; the server sends the encounter id in both fields.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Encounter, EncounterSub.ParticipantMessage, Direction.ToClient)]
    public sealed class EncounterParticipantMessage : ZoneMessage
    {
        /// <summary>The pending id (the server sends the encounter id here too).</summary>
        public uint Pending { get; set; }

        /// <summary>The encounter id.</summary>
        public uint EncounterId { get; set; }

        /// <summary>The text to print.</summary>
        public uint TextId { get; set; }

        /// <summary>The player it is about (0 for none).</summary>
        public ulong Player { get; set; }

        /// <summary>That player's name.</summary>
        public string Name { get; set; } = "";

        public override void Read(GamePacketReader reader)
        {
            Pending = reader.ReadU32();
            EncounterId = reader.ReadU32();
            TextId = reader.ReadU32();
            Player = reader.ReadU64();
            Name = reader.ReadStr();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Pending);
            writer.WriteU32(EncounterId);
            writer.WriteU32(TextId);
            writer.WriteU64(Player);
            writer.WriteStr(Name);
        }
    }
}

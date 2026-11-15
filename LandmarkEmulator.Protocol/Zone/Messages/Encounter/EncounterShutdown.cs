// EncounterBase 0x2C sub 0x6 (S→C): the encounter is over for the receiver (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Encounters.cs and the world channel's EncounterBroker before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EncounterShutdown, 0x2C sub 6, S→C [P]: after Terminate 0x79; the client's handler fires the mini-game UI's ":exit"
    /// event (0.695 FUN_143315580). Layout: <c>{header, u64 player, u32, u32}</c>: the receiver's guid, then two values
    /// the server sends as 0 (<see cref="Unknown14"/>, <see cref="Unknown18"/>).
    /// <para>Every EncounterBase packet starts <c>{u32 pending id, u32 encounter id}</c> after the u16 sub: the client finds
    /// its pending encounter by the pending id (manager +0x3e0c; FUN_143268a70 / FUN_143261290) and keeps the encounter id
    /// (game +0x32f28), echoing both in its requests; the server sends the encounter id in both fields.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Encounter, EncounterSub.Shutdown, Direction.ToClient)]
    public sealed class EncounterShutdown : ZoneMessage
    {
        /// <summary>The pending id (the server sends the encounter id here too).</summary>
        public uint Pending { get; set; }

        /// <summary>The encounter id.</summary>
        public uint EncounterId { get; set; }

        /// <summary>The receiver.</summary>
        public ulong Player { get; set; }

        /// <summary>Sent as 0 [?].</summary>
        public uint Unknown14 { get; set; }

        /// <summary>Sent as 0 [?].</summary>
        public uint Unknown18 { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Pending = reader.ReadU32();
            EncounterId = reader.ReadU32();
            Player = reader.ReadU64();
            Unknown14 = reader.ReadU32();
            Unknown18 = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Pending);
            writer.WriteU32(EncounterId);
            writer.WriteU64(Player);
            writer.WriteU32(Unknown14);
            writer.WriteU32(Unknown18);
        }
    }
}

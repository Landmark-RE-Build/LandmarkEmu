// EncounterBase 0x2C sub 0x79 (S→C): the encounter ends (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Encounters.cs and the world channel's EncounterBroker before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EncounterTerminate, 0x2C sub 0x79, S→C [P, 0.695 jump-table case 0x79 at 0x1433bdbcd]: the client cancels its
    /// encounter (FUN_142ca6d90(game, 0)) and leaves it (FUN_142d06480 → FUN_14331a850, which sends one RequestExit 0x6D
    /// when it was a participant). Layout: <c>{header, bool took too long}</c>: when set the client prints the code string
    /// "TookTooLong" (in neither build's CodeStringMappings.txt, so text id 0); a normal end sends false.
    /// <para>Every EncounterBase packet starts <c>{u32 pending id, u32 encounter id}</c> after the u16 sub: the client finds
    /// its pending encounter by the pending id (manager +0x3e0c; FUN_143268a70 / FUN_143261290) and keeps the encounter id
    /// (game +0x32f28), echoing both in its requests; the server sends the encounter id in both fields.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Encounter, EncounterSub.Terminate, Direction.ToClient)]
    public sealed class EncounterTerminate : ZoneMessage
    {
        /// <summary>The pending id (the server sends the encounter id here too).</summary>
        public uint Pending { get; set; }

        /// <summary>The encounter id.</summary>
        public uint EncounterId { get; set; }

        /// <summary>Prints "TookTooLong"; false for a normal end.</summary>
        public bool TookTooLong { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Pending = reader.ReadU32();
            EncounterId = reader.ReadU32();
            TookTooLong = reader.ReadBool();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Pending);
            writer.WriteU32(EncounterId);
            writer.WriteBool(TookTooLong);
        }
    }
}

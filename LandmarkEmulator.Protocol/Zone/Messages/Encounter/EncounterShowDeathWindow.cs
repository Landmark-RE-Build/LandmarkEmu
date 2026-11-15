// EncounterBase 0x2C sub 0x7D (S→C): the death window (rewrite Phase 4 lane L9; written by hand in
// Game/Combat/Encounters.cs and the world channel's EncounterBroker before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EncounterShowDeathWindow, 0x2C sub 0x7D, S→C [P]: "You have died." (RespawnHandler:Show; the client's game handler
    /// FUN_142cdc370 takes 0x7D / 0x7E itself). Layout: <c>{header}</c> with the encounter the player is in (0 for
    /// none; Game/Combat/Health.cs through Encounters.SendDeathWindow).
    /// <para>Every EncounterBase packet starts <c>{u32 pending id, u32 encounter id}</c> after the u16 sub: the client finds
    /// its pending encounter by the pending id (manager +0x3e0c; FUN_143268a70 / FUN_143261290) and keeps the encounter id
    /// (game +0x32f28), echoing both in its requests; the server sends the encounter id in both fields.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Encounter, EncounterSub.ShowDeathWindow, Direction.ToClient)]
    public sealed class EncounterShowDeathWindow : ZoneMessage
    {
        /// <summary>The pending id (the server sends the encounter id here too).</summary>
        public uint Pending { get; set; }

        /// <summary>The encounter id.</summary>
        public uint EncounterId { get; set; }

        public override void Read(GamePacketReader reader)
        {
            Pending = reader.ReadU32();
            EncounterId = reader.ReadU32();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Pending);
            writer.WriteU32(EncounterId);
        }
    }
}

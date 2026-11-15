// EncounterBase 0x2C sub 0x6C (C→S): the client enters an encounter (rewrite Phase 4 lane L9; read by hand in
// Game/Combat/Encounters.cs and the world channel's EncounterBroker before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EncounterRequestEntrance, 0x2C sub 0x6C, C→S [P]: sent after ZoneIsReady 0x6B. Layout: <c>{header, u64 (game
    /// +0x32508)}</c>; the u64 is never read (<see cref="Tail"/>). The back end answers PlayerEnter 2 to every participant
    /// and State 0x6A to the sender (Game/Combat/Encounters.cs, or the world channel's EncounterBroker).
    /// <para>Every EncounterBase packet starts <c>{u32 pending id, u32 encounter id}</c> after the u16 sub: the client finds
    /// its pending encounter by the pending id (manager +0x3e0c; FUN_143268a70 / FUN_143261290) and keeps the encounter id
    /// (game +0x32f28), echoing both in its requests; the server sends the encounter id in both fields.</para>
    /// <para>The header is read strictly: a body too short for it is dropped with a warning, as before.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Encounter, EncounterSub.RequestEntrance, Direction.ToServer)]
    public sealed class EncounterRequestEntrance : ZoneMessage
    {
        /// <summary>The pending id (the server sends the encounter id here too).</summary>
        public uint Pending { get; set; }

        /// <summary>The encounter id.</summary>
        public uint EncounterId { get; set; }

        /// <summary>Bytes the server never reads.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            Pending = reader.ReadU32();
            EncounterId = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Pending);
            writer.WriteU32(EncounterId);
            writer.WriteBytes(Tail);
        }
    }
}

// EncounterBase 0x2C sub 0x6D (C→S): the client leaves an encounter (rewrite Phase 4 lane L9; read by hand in
// Game/Combat/Encounters.cs and the world channel's EncounterBroker before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EncounterRequestExit, 0x2C sub 0x6D, C→S [P]: the player leaves (the client also sends it itself once a Terminate
    /// 0x79 ends its encounter, FUN_14331a850). Layout: <c>{header}</c>; anything after it is <see cref="Tail"/>.
    /// <para>Every EncounterBase packet starts <c>{u32 pending id, u32 encounter id}</c> after the u16 sub: the client finds
    /// its pending encounter by the pending id (manager +0x3e0c; FUN_143268a70 / FUN_143261290) and keeps the encounter id
    /// (game +0x32f28), echoing both in its requests; the server sends the encounter id in both fields.</para>
    /// <para>The header is read strictly: a body too short for it is dropped with a warning, as before.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Encounter, EncounterSub.RequestExit, Direction.ToServer)]
    public sealed class EncounterRequestExit : ZoneMessage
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

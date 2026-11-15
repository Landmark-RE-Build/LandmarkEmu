// EncounterBase 0x2C sub 0x67 (C→S): the answer to an encounter invitation (rewrite Phase 4 lane L9; read by hand in Game/Combat/Encounters.cs and
// the world channel's EncounterBroker before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// EncounterInvitationResponse, 0x2C sub 0x67, C→S [P] (writer FUN_143350240; the client also auto-accepts one
    /// invitation kind). Layout: <c>{header, u64 player, u8 accept}</c>; the server reads only the accept byte (a decline
    /// takes the player out of the encounter: Game/Combat/Encounters.cs, or the world channel's EncounterBroker).
    /// <para>Every EncounterBase packet starts <c>{u32 pending id, u32 encounter id}</c> after the u16 sub: the client finds
    /// its pending encounter by the pending id (manager +0x3e0c; FUN_143268a70 / FUN_143261290) and keeps the encounter id
    /// (game +0x32f28), echoing both in its requests. The header is read strictly: a body too short for it is dropped with
    /// a warning, as before.</para>
    /// <para>Lenient after the header, as the server always read it: a body that ends before the guid or the accept byte
    /// sets <see cref="ZoneMessage.Truncated"/> and reads the missing values as 0 / decline (the bytes left over are
    /// <see cref="Tail"/>). Any accept byte but 0 accepts.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Encounter, EncounterSub.InvitationResponse, Direction.ToServer)]
    public sealed class EncounterInvitationResponse : ZoneMessage
    {
        /// <summary>The pending id.</summary>
        public uint Pending { get; set; }

        /// <summary>The encounter id.</summary>
        public uint EncounterId { get; set; }

        /// <summary>The player the answer is about, never read by the server (0 when the body ends before it).</summary>
        public ulong Player { get; set; }

        /// <summary>The accept byte as it came (0 = decline; also when the body ends before it).</summary>
        public byte AcceptByte { get; set; }

        /// <summary>The answer: any accept byte but 0.</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public bool Accept => AcceptByte != 0;

        /// <summary>The bytes after the accept byte (or all bytes after the header the guid or the byte did not read from).</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        /// <summary>How many of the two fields after the header Read found (2 for a full body), for Write.</summary>
        private int fieldsRead = 2;

        /// <summary>How many of the two fields after the header the body held: 0, 1 (the guid) or 2 (also the accept byte).</summary>
        [Newtonsoft.Json.JsonIgnore, System.Text.Json.Serialization.JsonIgnore]
        public int FieldsRead => fieldsRead;

        public override void Read(GamePacketReader reader)
        {
            Pending = reader.ReadU32();
            EncounterId = reader.ReadU32();
            fieldsRead = 0;
            if (reader.TryReadU64(out ulong player))
            {
                Player = player;
                fieldsRead = 1;
                if (reader.TryReadU8(out byte accept))
                {
                    AcceptByte = accept;
                    fieldsRead = 2;
                }
            }
            Truncated = fieldsRead < 2;
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            writer.WriteU32(Pending);
            writer.WriteU32(EncounterId);
            if (fieldsRead >= 1)
                writer.WriteU64(Player);
            if (fieldsRead >= 2)
                writer.WriteU8(AcceptByte);
            writer.WriteBytes(Tail);
        }
    }
}

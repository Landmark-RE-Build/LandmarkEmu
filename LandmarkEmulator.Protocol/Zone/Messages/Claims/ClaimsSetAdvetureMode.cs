// Claims 0xF9 sub 0x43 (C→S): a site switches between Play and Edit mode (rewrite Phase 5 wave D, lane L6; the switch of
// Game/Sites/Claims.cs read it by hand before).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// SetAdvetureMode (ClaimsPacketSetAdventureStatus), ClaimsBase 0xF9 sub 0x43 (u8), C→S [P] (F5 / the Play Mode
    /// button: Lua Claims.ToggleAdventureStatus, 0.695 FUN_1435e62a0 → FUN_142dd09b0; 0.589 FUN_142d33110):
    /// <c>{u64 claim, u32 status (2 play, 1 edit), u8 1}</c>. Claim 0 is the requester's own site.
    /// <para>Lenient (wave D, approved under the malformed-only rule; the old switch case read the two fields by hand and
    /// threw on a body shorter than 12 bytes): a body shorter than 12 bytes reads with <see cref="ZoneMessage.Truncated"/>
    /// set (nothing is done); the client's trailing u8 and any other bytes after the two fields are the
    /// <see cref="Tail"/>.</para>
    /// </summary>
    [ZoneMessage(ZoneBase.Claims, ClaimsSub.SetAdvetureMode, Direction.ToServer)]
    public sealed class ClaimsSetAdvetureMode : ZoneMessage
    {
        public ulong Claim { get; set; }
        /// <summary>The mode asked for: 2 Play, 1 Edit.</summary>
        public uint Status { get; set; }
        /// <summary>Bytes after the fields the server reads (the client's trailing u8 1), kept so a longer body still
        /// reads as before.</summary>
        public byte[] Tail { get; set; } = Array.Empty<byte>();

        public override void Read(GamePacketReader reader)
        {
            // Lenient (see the summary; the old reader threw here): a body shorter than 12 bytes is not acted on
            // (Truncated) and kept whole in the Tail.
            if (reader.BytesRemaining < 12)
            {
                Truncated = true;
                Tail = reader.ReadToEnd();
                return;
            }
            Claim = reader.ReadU64();
            Status = reader.ReadU32();
            Tail = reader.ReadToEnd();
        }

        public override void Write(GamePacketWriter writer)
        {
            // Truncated: Read consumed nothing but the Tail, so Write gives back only that (the mirror of Read on a short
            // body, docs/packets/recipe.md "Strict or lenient").
            if (!Truncated)
            {
                writer.WriteU64(Claim);
                writer.WriteU32(Status);
            }
            writer.WriteBytes(Tail);
        }
    }
}

// The sub-opcodes of the Encounter family 0x2C the server reads or sends (rewrite Phase 4 lane L9, the per-family recipe
// in docs/packets/recipe.md).
namespace LandmarkEmulator.Protocol.Zone.Messages
{
    /// <summary>
    /// The sub-opcodes of EncounterBase 0x2C (u16 sub, both directions; docs/encounters.md) that the server reads or sends.
    /// Written by hand, next to the family's messages: the client's packet-id tables do not list this family, so
    /// tools/refactor/zone_subs.py generates no <c>Zone/Subs/EncounterSub.cs</c>. 0.695 dispatch: the game handler
    /// FUN_142cdc370 takes 0x7D / 0x7E itself and passes the rest to the encounter manager (vtable +0x18 FUN_1433bd040,
    /// whose jump table has the cases 2, 3, 4, 5, 6, 0x66, 0x6A, 0x6B, 0x72, 0x78, 0x79, 0x82).
    /// </summary>
    public static class EncounterSub
    {
        public const uint PlayerEnter = 0x2;
        public const uint Shutdown = 0x6;
        public const uint InvitationResponse = 0x67;
        public const uint DuelInvitationResponse = 0x69;
        public const uint State = 0x6A;
        public const uint ZoneIsReady = 0x6B;
        public const uint RequestEntrance = 0x6C;
        public const uint RequestExit = 0x6D;
        public const uint DetailsResponse = 0x72;
        public const uint ParticipantMessage = 0x78;
        public const uint Terminate = 0x79;
        public const uint CancelPending = 0x7C;
        public const uint ShowDeathWindow = 0x7D;
        public const uint HideDeathWindow = 0x7E;
    }
}

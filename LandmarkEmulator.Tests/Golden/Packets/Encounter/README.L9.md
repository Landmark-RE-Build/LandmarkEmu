# Encounter 0x2C goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L9) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-<case>.hex` | `Packets/Combat/EncounterGoldenTests` | what two duellists are sent on the world's in-process back end: a duel started (DetailsResponse 0x72, ZoneIsReady 0x6B), DuelInvitationResponse 0x69 (accept, decline, short), RequestEntrance 0x6C (PlayerEnter 2, State 0x6A), RequestExit 0x6D (Terminate 0x79, Shutdown 6), InvitationResponse 0x67, CancelPending 0x7C, an unhandled sub, short and empty bodies, the death window 0x7D / 0x7E and a ParticipantMessage 0x78. |
| `Broker-<case>.hex` | `Packets/Combat/EncounterBrokerGoldenTests` | what the world-channel service's EncounterBroker sends to the gateway (and, in the description line, whether it took each request): a duel the zone created and accepted with 0x69 (also declined, short), RequestEntrance 0x6C by one and by both, RequestExit 0x6D, InvitationResponse 0x67, CancelPending 0x7C, an unknown sub, a short body, a forfeit from the zone. |

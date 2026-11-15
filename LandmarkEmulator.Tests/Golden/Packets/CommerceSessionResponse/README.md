# CommerceSessionResponse 0x78 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L8) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.hex` | `Packets/Economy/CommerceSmallFamiliesGoldenTests` | what the player is sent for a CommerceSessionRequest 0x77 (empty, with a body) fed through the receive path: the telemetry stage's CommerceSessionResponse 0x78 {false, ""}. |

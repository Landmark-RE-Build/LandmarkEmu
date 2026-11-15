# PreferencePacket 0x03 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L10) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Send-<case>.hex` | `Packets/Characters/PreferencePacketGoldenTests` | PreferencePacket 0x03 at login (Game/Characters/Preferences.cs SendOwn), what the player is sent: the live default document, and a stored one. The same test feeds the client's documents through the receive path (no reply; it checks what the player keeps). |

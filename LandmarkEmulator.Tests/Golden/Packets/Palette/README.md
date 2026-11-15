# Palette 0xF5 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L7) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Update.hex` | `Packets/Construction/PaletteGoldenTests` | PaletteUpdate (5) of a character without saved slots (the empty character database). |
| `World-Requests.txt` | `Packets/Construction/PaletteGoldenTests` | what the sender is sent for AddEntry (3) / DeleteEntry (4) of another palette, short ones, SlotUpdates (7), Create (1) and an unknown sub. |

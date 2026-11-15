# PlayerUpdate 0x26 (the L3 slice; files `L3-*`) goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L3) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `L3-InteractionInfoReply.hex`, `L3-ManagedObject.hex` | `Packets/Fixtures/PlayerUpdateFixturesGoldenTests` | `Props.SendInteractionInfo` (0x6A) and the ManagedObject (0x4D) release of a moving platform part. |
| `L3-DisplayPropText-To.hex` / `-By.hex`, `L3-UpdatePropName.txt` | `Packets/Fixtures/PlayerUpdatePropTextGoldenTests` | DisplayPropText (0x79) to one player and to the players near a spot; the UpdatePropName (0x7C) bodies. |

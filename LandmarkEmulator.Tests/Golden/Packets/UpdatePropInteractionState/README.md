# UpdatePropInteractionState 0xFD goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L3) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Animation.hex`, `World-Effect.hex`, `World-Launch.hex` | `Packets/Fixtures/UpdatePropInteractionStateGoldenTests` | a simple animation (behaviour 0), a composite effect (behaviour 1) and a Fireworks Emitter launch to viewers. |
| `Request.txt` | the same | settings changes (behaviour 2) fed through the receive path: the packets the sender is sent (none) and the lines `PropSettings` logs. |

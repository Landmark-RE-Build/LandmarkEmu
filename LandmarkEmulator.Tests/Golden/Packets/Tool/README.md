# Tool 0x117 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L7) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Activate.txt` | `Packets/Construction/ToolGoldenTests` | the build tool the server remembers after each Activate (1) case fed through the receive path (by tool, by item, over-long, short, empty, an unknown sub), with what the sender was sent. |
| `World-UndoStack.hex` | `Packets/Construction/ToolGoldenTests` | UndoStackChange (2) after two remembered prop moves, a refused undo and a refused redo. |

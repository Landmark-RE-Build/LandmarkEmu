# Recipe 0x42 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L5) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `Send-<case>.hex` | `Packets/RecipeGoldenTests` | each server send called directly: the station window opened (7) and closed (0x24), the start / cancel / complete responses (2 / 4 / 5), AddRecipe (8), Hide / Unhide (0x1F / 0x20). |
| `Request-<case>.hex` | the same | what the player is sent for each request fed through the receive path, with the game tables empty. |

# Chest 0xFF goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L3) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-EnableWindow.hex`, `World-Request-<case>.hex`, `World-Watchers.hex` | `Packets/Fixtures/ChestGoldenTests` | a click on a chest (EnableWindow 1); what the sender is sent for client requests fed through the receive path (InventoryListRequest 3 and its refusals, StopObservingChest 2, short, over-long, an unknown sub); ItemAdd (5) / ItemDelete (6) to the player looking into the chest. |

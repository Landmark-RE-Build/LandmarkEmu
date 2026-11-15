# Inventory 0x2D goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L5) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `ItemTooltip-<case>-<kind>.hex` | `Packets/ModelMappingGoldenTests (core test)` | the ItemTooltipReply body (sub 0x12, sub byte included) for definitions that reach each lookup the reply makes, as an instance tooltip, a definition tooltip and a short instance tooltip. |
| `Request-<case>.hex` | `Packets/InventoryGoldenTests` | what the player is sent for each request fed through the receive path (transfers, tooltips (two of them answered with ItemTooltipReply 0x12), delete, auto-resupply, rearrange, equip, activate, overflow, an unknown sub). |
| `Send-<case>.hex` | the same | ShowActivationFailure 0x1E and the storage growth of a storage expander (SetSize 0x17, SetVoxelStorage 0x1D). |
| `Send-GrapplingHookEquipped.hex` | the same | GrapplingHookEquipped 0x18 {bool} as the first ClientIsReady sends it (Game/Sessions/ZoneIn.cs, lane L12's site). |

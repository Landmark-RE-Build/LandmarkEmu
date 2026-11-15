# ClientInGamePurchase 0xD0 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L8) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.hex` | `Packets/Economy/ClientInGamePurchaseGoldenTests` | ClientInGamePurchase 0xD0 {u32, u32, u32} fed through the receive path: the PlayerUpdate 0x26 sub 0x4B purchase result {first, second, code}, the chat line, and for a purchase the item and Lumens updates; no bundle, the bundle in the first or second field, bought, over-long, short and empty bodies. |

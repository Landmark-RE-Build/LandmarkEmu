# ClaimVendor 0x112 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L8) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-<case>.hex`, `World-<case>-Watcher.hex` | `Packets/Economy/ClaimVendorGoldenTests` | ClaimVendorBase as the buyer and a player with the vendor's window open receive it: Open (UpdateInventory 1), PurchaseItem 7 (unknown, too poor, bought, own), SetPrice 2 (not the owner's, the owner's), ListItem 4 (empty slot, no vendor prop), StopObserving 6, short bodies, an unknown sub, vendor shops off. |

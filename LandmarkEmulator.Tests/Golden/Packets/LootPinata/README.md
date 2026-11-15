# LootPinata 0xFB goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L3) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Spawn.hex`, `World-Ownerless.hex`, `World-Request-<case>.hex` | `Packets/Fixtures/LootPinataGoldenTests` | SpawnLoot (1) / RemoveLoot (2) to the owner; an ownerless bag to two viewers; PickupLoot (5) and RequestClaimOwnerlessLoot (7) fed through the receive path, with short, over-long and unknown-sub cases. |

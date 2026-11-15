# SendZoneDetails 0x2E goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L11) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `Body-406.hex`, `Body-Unknown.hex`, `Body-407.hex` | `Packets/World/ZoningGoldenTests` | `Landscapes.ZoneDetailsOf` (its packet body): the live capture's body (406, and a zone the landscape table lacks) and a landscape of the table with its own values swapped in (407). |
| `World-Rezone-<case>.hex` | the same | what a re-zone queues, in its order (ClientBeginZoning, SendZoneDetails, the changed-cell manifest): on the same landscape, onto 407, with a facing. |

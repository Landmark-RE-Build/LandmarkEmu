# WarpNetwork 0x113 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L11) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-<case>.hex` / `World-<case>-B.hex` | `Packets/World/TravelGoldenTests` | WarpNetworkClientRequest (sub 4) fed through the receive path: the network (sub 2 ZoneNetwork, two crystals on two layers, or none), warps (too poor, paid, unknown or same node, short), another type, short and empty bodies, another sub; what a player beside them gets (`-B`). |

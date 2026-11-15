# Claims 0xF9 (the L2 slice; files `L2-*`) goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the Sites lane (L2) and is kept with its files; `README.L3.md` describes the L3 slice (sub 0x61).

| Files | Test | What they record |
|---|---|---|
| `L2-World-<case>.hex` | `Packets/Sites/ClaimsGoldenTests` | the world's sends of `Game/Sites` called directly, the owner's packets then a visitor's: the full site list, the lost-connection notice, the site game info, client-only sites, a server site, a granted and a moved site, upkeep paid, a site's inventory, Play / Edit Mode, abandoning sites, a refused placement result. |
| `L2-World-Request-<case>.hex` | `Packets/Sites/ClaimsGoldenTests` | what the owner and the visitor are sent for each Claims request fed through the receive path (0x19 to 0x63, with refusals, short and over-long bodies, an unknown sub and no sub). |

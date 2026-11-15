# AreaDefinition 0xEA goldens

Recorded on the unchanged server code before the family moved onto its new-form models (docs/packets/recipe.md, commit
A). A structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L6) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-SendAll-<case>.hex` | `Packets/Games/AreaDefinitionGoldenTests` | SetDefinitions (sub 1) of a landscape without areas and with two areas. |
| `World-Request-<case>.hex` | `Packets/Games/AreaDefinitionGoldenTests` | what the requester and an onlooker on the same landscape are sent for CreateTriggerAreaRequest (7), UpdateDefinition (3), RemoveDefinition (4) and TransferShape (2) fed through the receive path (refused, made, changed, removed, moved; short, empty and over-long bodies), the Linking Area prop hooks (saved, removed), a sub the server does not read, an unknown sub and a packet without a sub. |

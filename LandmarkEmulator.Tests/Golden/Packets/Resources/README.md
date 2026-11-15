# Resources 0xC4 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L10) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Send-<case>.hex` | `Packets/Characters/ResourcesGoldenTests` | Resources 0xC4 sends of Game/Characters/CharacterResources.cs, what the player is sent: Energy and Stamina at world entry (SetCharacterResource sub 2), one own pool, another entity's Life with and without the MAX_VALUE variable, and the empty SetCharacterResources sub 1 that clears an entity's records. The header's sequence follows the deterministic world's clock. |

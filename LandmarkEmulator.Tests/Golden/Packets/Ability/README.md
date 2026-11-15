# Ability 0x27 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L9) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `CasterInfo-<ability>.hex` | `Packets/ModelMappingGoldenTests (core test)` | the caster-info reply body of each movement ability after `MovementEffects.Describe` (its client-run movement effects, cost, cooldown, kind), and of ability 1, which has none. |

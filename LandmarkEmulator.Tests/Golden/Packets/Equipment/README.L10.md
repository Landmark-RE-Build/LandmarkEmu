# Equipment 0xCB goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L10) and is kept with its files (named README.L10.md: a new family folder is not in tools/refactor/lanes.tsv yet, and the index test reads the owner of a plain README.md from that table).

| Files | Test | What they record |
|---|---|---|
| `World-SetSlot.hex` | `Packets/Characters/EquipmentGoldenTests` | EquipmentBase 0xCB sub 2 SetCharacterEquipmentSlot as the player is sent it: a worn item, a weapon with its glow, a quiver that replaces the off hand's model, an empty model. |
| `World-UnsetSlot.hex` | `Packets/Characters/EquipmentGoldenTests` | EquipmentBase 0xCB sub 3 UnsetCharacterEquipmentSlot {u32 profile, u64 character, u32 slot}. |

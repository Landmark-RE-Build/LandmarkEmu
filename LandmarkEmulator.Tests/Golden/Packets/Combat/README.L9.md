# Combat 0x24 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L9) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.hex` | `Packets/Combat/CombatGoldenTests` | what the player is sent for each CombatBase request fed through the receive path (none is answered): AutoAttackTarget 2, AutoAttackOff 3, SingleAttackTarget 4, a short and a long sub 2, an unhandled sub, an empty body. |
| `World-LastDamage-HitConfirmed.hex` | `Packets/Combat/CombatGoldenTests` | LastDamageTime 0x0D {u64 attacker} to the player who landed a hit (`Health.HitConfirmed`). |
| `World-BossDisplay-<On\|Off>.hex` | `Packets/Combat/CombatGoldenTests` | EnableBossDisplay 0x0A {u64 entity, bool on} as the creatures send it (`Creatures.SendBossDisplay`, lane L10's site). |

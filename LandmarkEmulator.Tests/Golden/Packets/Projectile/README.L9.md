# Projectile 0xEE goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L9) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-<case>.hex` | `Packets/Combat/ProjectileGoldenTests` | what two viewers are sent by `Projectiles`: Create 1 (the definition's speed with the aim point's distance as the range, a speed and range of its own, no direction), Delete 3 (a hit, a miss), and both while one viewer waits for its re-zone. |

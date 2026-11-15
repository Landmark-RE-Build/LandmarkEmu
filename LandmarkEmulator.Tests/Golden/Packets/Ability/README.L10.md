# Ability 0x27 goldens (the L10 slice)

Recorded on the unchanged server code before the sites moved onto their models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to lane L10 and lists its `L10-*` files.

| Files | Test | What they record |
|---|---|---|
| `L10-World-Pose-<case>.hex`, `L10-World-Pose-<case>-Observer.hex` | `Packets/Characters/LineAndPoseGoldenTests` | AbilityPlayAnim 0x12 of a story creature's kept mood and stance (Game/Npc/Creatures.Story.cs SendPose) to a player who newly sees it: mood and stance, mood only, and a creature at the defaults (nothing). The creature's guid is replaced by `0x7D800BCC`. |

# Prop 0xED goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L3) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Placement.hex`, `World-UndoMove.hex`, `World-Request-<case>.hex` | `Packets/Fixtures/PropGoldenTests` | a palette placement off and on a build site, an undo of a move, and what the owner, a visitor and a player further off are sent for every client sub fed through the receive path. |
| `World-DevTint.hex`, `World-RespawnLook.hex` | `Packets/Fixtures/PropGoldenTests` | the dev tint and its reset (PlayerUpdate 0x7A SetPropTint), and a Respawn Point's look changed, upright (Ability 0x27 sub 0x12 PlayAnim) and tilted (removed, spawned again). |
| `World-TeleportEffect-<case>.txt`, `World-ManagedTeleport-<case>.txt` | `Packets/Fixtures/TeleporterTypedTests` | the Translocation Pad requests (TeleportBase 0xFC subs 9 and 10, read by Props.TeleportEffect / ManagedTeleport) for every kind of body: what the traveller and a player beside them are sent (packets as hex), and the Props log lines. |

# PlayerUpdate 0x26 goldens (the L9 slice; files `L9-*`)

Recorded on the unchanged server code before the Combat lane's PlayerUpdate subs moved onto their models
(docs/packets/recipe.md, commit A). A structural commit leaves every file here unchanged; `../../README.md` has the
format and how to re-record. This README belongs to lane L9 and lists its `L9-*` files.

| Files | Test | What they record |
|---|---|---|
| `L9-World-Death-<Victim\|Viewer>.hex` | `Packets/Combat/PlayerUpdateCombatGoldenTests` | a player killed by another: KnockedOut 0x39, the state delta 0x51, the respawn list and Hitpoints, as the victim and a player on the same landscape get them. |
| `L9-World-Hurt-<case>.hex` | `Packets/Combat/PlayerUpdateCombatGoldenTests` | ClientUpdate Hitpoints and the Life resource for damage that does not kill and a heal. |
| `L9-World-Revive-<case>.hex` | `Packets/Combat/PlayerUpdateCombatGoldenTests` | StartRevive 0x42 (reviver, a viewer near the body), ReadyToRevive 0x44 (the dead player), StopRevive 0x43 (the reviver). |
| `L9-World-ReviveAnswer-<case>.hex` | `Packets/Combat/PlayerUpdateCombatGoldenTests` | the dead player's ReadyToReviveResponse 0x3D: accept (revived in place), decline, an empty body, an answer nobody asked for; the dead player's packets, then the reviver's. |
| `L9-World-Respawn-<case>.hex` | `Packets/Combat/PlayerUpdateCombatGoldenTests` | the death window's Respawn 0x3B fed through the receive path: types 10, 11, 12, an unknown type, an empty body, a living player. |
| `L9-World-Hit-<case>.hex` | `Packets/Combat/PlayerUpdateCombatGoldenTests` | PlayCompositeEffect 0xB: a melee and a ranged impact, an effect on a character (own length, timed), one at a place. |
| `L9-World-Body-<case>.hex` | `Packets/Combat/PlayerUpdateCombatGoldenTests` | UpdateCharacterStateDelta 0x51 of a dead body: laid down, told to a newcomer, lifted. |

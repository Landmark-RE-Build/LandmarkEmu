# Player goldens

The bytes the unchanged server sends for one player, recorded before the player's state moves out of `WorldSession`
(docs/refactor-plan.md). A structural commit must leave every file here unchanged; see `../README.md` for the format
and for how to re-record.

| Folder | Test | What it records |
|---|---|---|
| `LoginBurst/Newcomer-Alpha/`, `LoginBurst/Observer-Bravo/` | `Rules/PlayerLoginGoldenTests` | A whole login, one file per client step (zone connect, ClientIsReady, ClientFinishedLoading, first movement, loading screen down, first steps, full-character requests): what the newcomer was sent, and what a player already in the world nearby was sent. `2-ClientIsReady.hex` is large (the tint and prop tables). |
| `Reattach/`, `ReattachTimeout/`, `Transfer/` (`Reattacher-Alpha/` or `Arrival-Alpha/`, `Observer-Bravo/`) | `Rules/PlayerSessionEndGoldenTests` | A connection the gateway attaches again (`WorldSession.OnReattach`), one file per client step: after a zone restart with the client reporting its position, without a report (re-zoned at the saved spot after the wait), and as an arrival from another world; what the re-attached player and a player already in the world nearby were sent. |
| `Logout/`, `DroppedWhileLoading/` (`Leaver-Alpha/`, `Observer-Bravo/`) | `Rules/PlayerSessionEndGoldenTests` | ClientLogout and the gateway's connection-closed (`LinkClosed`, `PlayerManager.Leave`) for a player in the world, and a connection that closes before its player entered the world. |
| `SendSelf/` | `Rules/PlayerLoginGoldenTests` | SendSelfToClient of each fixture character, and the order of its zone-connect packets. |
| `AddLightweightPc/`, `LightweightToFullPc/`, `EquipmentSlots/` | `Rules/PlayerGoldenTests` | How each fixture is shown to other clients. |
| `OffHandChange/`, `SendEquipmentChanges/` | `Rules/PlayerGoldenTests` | The off hand following the main hand; who hears of an equipment change and what. |
| `Items/`, `ActionBar/`, `StreamsOnHold/` | `Rules/PlayerGoldenTests` | Item, coin and action-bar changes step by step; the stream hold flags over time. |
| `Movement/` | `Rules/PlayerMovementGoldenTests` | A movement replay (the mover's state and what mover and observer were sent per frame) and `ToRemoteFrame`. |

The fixture characters (Alpha, Bravo, Charlie), their items, the fixture game tables and the empty test database
are in `Support/PlayerGoldenWorld.cs` and `Support/PlayerGoldenDatabase.cs`; the movement frames in
`Support/PlayerGoldenFrames.cs`. SendSelf's creation date is a local time; under the goldens' manual clock
`GameClock.FromLocalTime` sends it as UTC, so it is the same on every machine (`PlayerGoldenWorld.ExpectCreationDate`
checks that it is there once).

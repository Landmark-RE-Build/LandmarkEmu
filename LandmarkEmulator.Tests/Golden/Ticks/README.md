# World-tick goldens

What both clients of a small populated scene receive while the world ticks by itself, recorded on unchanged server
code (the rework's step 1b-ticks; `docs/refactor-plan.md`). The tests are
`LandmarkEmulator.Tests/Ticks/WorldTickGoldenTests.cs`; the harness is `Support/TicksScene.cs` (the scene) and
`Support/TicksWorld.cs` (the server's tick, system by system, in `HostedService.cs`'s order;
`Ticks/WorldTickListTests.cs` fails when the two lists differ).

Each scene runs in a deterministic `FakeWorld` (manual clock, seeded random numbers, run-time state reset) on
landscape 9950 with flat test ground, two players (Alpha, Bravo) in range of each other. A tick moves the clock, then
runs every system in the server's order; in its network step the client packets and server actions queued for that
tick go in first, then each session is flushed. So what a system queues reaches the client one tick later, as on the
server.

| Folder | Scene |
|---|---|
| `Streaming/` | Props, trees and creatures stream in and out as Bravo walks 200 m east and back, Alpha a little south. |
| `Creatures/` | A kobold's AI (wander, aggro, chase, attacks), Alpha kills it (loot from the baked content tables), it respawns 3 minutes later. |
| `Trees/MinMax/` | The default respawn model: a small island's tree census, trees felled until a pool is below its minimum, one respawn elsewhere 30 minutes later. |
| `Trees/InPlace/` | The in-place model (setting ProceduralRespawn `inplace`): a felled tree regrows where it stood. |
| `Rezone/` | Bravo re-zones with a chat line already queued, is retargeted while loading, zones in twice, its loading screen drops, then a short move settles. |
| `Flush/` | One session's flush order: events (in order, a waiting one holds the rest), raw packets, other players' movement, the queue. |

Files per scene:

- `timeline.txt`: one line per tick and client that received anything: `#index` (in that client's `.hex` file) and
  the opcode bytes, runs of the same opcode shown once (`#12-#20 260062000000 x9`); `==` lines are the scene's notes.
  Compared line by line: it pins in which tick each packet went out.
- `Alpha.hex`, `Bravo.hex`: every whole wire packet that client got, in order (`Golden.MatchPackets`).

Re-record only on a commit that has not changed product code, then check the other test order:

```bash
GOLDEN_RECORD=1 TEST_FILTER=WorldTickGoldenTests tools/refactor/buildq.sh test
git diff --stat LandmarkEmulator.Tests/Golden/Ticks
TEST_ORDER=reverse tools/refactor/buildq.sh test     # the whole suite; must pass without changing a file
```

Left out of the test tick (`WorldTick.NotRun`, with the reasons): the heartbeat (login database), site games (the
client's site-game tables) and the five terrain systems (the Environment Server's stores are shared by the whole test
process and not reset).

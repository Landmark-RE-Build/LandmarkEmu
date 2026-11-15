# Dev-command golden

What every dev command does, recorded on unchanged server code by `Rules/DevCommandGoldenTests.cs` (harness:
`Support/DevCommandRecorder.cs`). It proves that splitting the command switch of `DevCommands.Run` into command groups
(docs/refactor-plan.md, "Partial files and the size guard") left every command as it was.

One file per command of the usage table (`DevCommands.Usages`, kept equal to the case labels by
`Rules/DevCommandUsageTests.cs`): `<command>.txt`. Each file runs (a) the bare command name and (b) one or two lines
with representative arguments from its usage line (`DevCommandGoldenTests.Arguments`), each in a fresh deterministic
world with an admin (DevAlpha, who runs the line) and a second, non-admin player (DevBravo) two metres away; both are
the line's players. Per line:

- the header `> <line>: replies n, A n, B m`, then `| thrown <exception types>` (first-chance, on the test thread),
  `| escaped`, `| log <other loggers' events per level>`, `| pending n` (queued session events that could not run),
  `| closed A,B`;
- `  reply <text>`: what `DevCommands.Run` returned (usage lines, refusals);
- `  log <level> <text>`: every line the `DevCommands` logger wrote (the commands' own results, "Dev command run for
  ...", "Unknown dev command");
- `  A <hex>` / `  B <hex>`: every whole wire packet the admin / the other player was sent.

Lines that touch what the test world cannot stand in for (files next to the server or in the client's game data,
background work that writes world files, other threads that answer at their own time) are listed as
`> <line>: skipped (<reason>)` (`DevCommandGoldenTests.Skipped`).

A structural step must leave every file identical. Re-record only on unchanged product code, in a tests-only commit:

```bash
GOLDEN_RECORD=1 TEST_FILTER=DevCommandGolden tools/refactor/buildq.sh test
TEST_ORDER=reverse tools/refactor/buildq.sh test      # must pass without changing a file
```

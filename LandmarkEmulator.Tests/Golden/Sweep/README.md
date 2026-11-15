# Sub-sweep goldens

What the server does with every client packet number it can be sent: one file per zone family
(`<base>-<server name>.txt`), recorded by `Handlers/SubSweepGoldenTests.cs` (docs/refactor-plan.md, step 1b-sweep).

- Inputs: every family and sub-opcode of `Tests/Data/client-subs-695.tsv` (u8 families: all 256 values, also the
  ones the server does not read), each with the bodies `empty`, `zero1` / `zero2` / `zero4` / `zero7` (1, 2, 4 and 7 zero bytes), `zero64` (64 zero
  bytes), `ff64` (64 bytes 0xFF) and the well-formed bodies the other tests feed (`fixture:<name>`,
  `Support/SweepFixtures.cs`); a family with a sub-opcode also gets the packet with the base only, no sub bytes
  (`- base-only`, the first case of its file).
- Scene: a fresh deterministic world per case, the sender (`A`) and an observer in range (`B`)
  (`Support/SweepRecorder.cs`).
- One header line per case:
  `<sub> <body>: A <packets to the sender> B <packets to the observer> | unanswered "<family>" <sub> x<n> | thrown <Exception> x<n> | escaped <Exception> | log T<n> D<n> I<n> W<n> E<n> F<n> | closed A,B`
  (parts that are empty are left out), then one line per packet, `  A <hex>` / `  B <hex>`: the whole wire packet
  (opcode bytes + body) as the client receives it.
- Log text is never compared, only the count of events per level on the test thread; exceptions are counted by type
  on the test thread, caught or not.

`Admin/` holds the admin pass (`SubSweepGoldenTests.AdminFamily_MatchesTheGolden`): the Admin family 0x1F and the
Command 0x1E subs the client's packet-id table lists as admin commands (0x3EB to 0x50F) plus the two plain Command
subs the server gates as admin commands (0x3EA AddItem, 0x4FA VaultCollectionItemById), in the same scene and form,
with both players named in the world's `Admins` setting (the plain pass records the admin gates refusing).

A structural step of the rework must leave every file unchanged. Re-record only on a commit without product
changes, as its own commit (`../README.md`).

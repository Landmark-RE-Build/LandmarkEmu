# Handler-table golden

Every zone attribute of the world server and the protocol project (`[ZoneMessage]` models, `[ZoneMessageHandler]`
methods, and the family / sub / pre-dispatch attributes the rework adds), one line each, recorded by
`Handlers/HandlerTableGoldenTests.cs` (docs/refactor-plan.md, step 1b-sweep):

`<key> | <legacy opcode> | handler|message <Attribute>(<other properties>) | <declaring type>.<method>(<parameters>)`
or `... | <model type> : IReadable, IWritable`.

- **Key:** the packet's family, sub and direction: `Chat 0x13`, `PlayerUpdate 0x26 sub 0x3B`,
  `Command 0x1E sub 0x20 ToServer`. A legacy opcode value is keyed by the family and sub its wire bytes carry (no
  direction: the legacy form has none), a new-form model by its attribute, a new-form handler by the model it takes.
  `(no family)`: the pre-dispatch stages.
- **Legacy opcode:** the attribute's `ZoneMessageOpcode` value, hex and name, or `-` (new form, or none).

One file per family, so parallel lanes never edit the same golden file:

- `0x<base>-<Family>.txt`: the lines of the family's own lane (`tools/refactor/packet-owners.tsv`, family row);
- `0x<base>-<Family>-<lane>.txt`: the lines of the subs another lane owns (`0x001E-Command-L1a.txt`: the ignore sub
  of Command (friend-confirm 0x14 stays with L13), `0x0026-PlayerUpdate-L9.txt`: the revive subs);
- `PreDispatch.txt`: the pre-dispatch stages of the receive path.

Lines are sorted by base, sub, direction, then text. A commit that adds, moves or removes a model or a handler records
its family's file in the same commit (`GOLDEN_RECORD=1 TEST_FILTER=HandlerTableGolden tools/refactor/buildq.sh test`);
the reviewed diff must show only moves, renames and sub registrations that replace a switch case, never an opcode that
lost its handler. A file the table no longer writes fails `EveryGoldenFile_IsAFileOfTheTable`: delete it in the same
commit.

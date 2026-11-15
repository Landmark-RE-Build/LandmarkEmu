# Golden files

Recorded outputs of the unchanged server code: packet bodies, whole wire-packet sequences and text dumps. Tests
produce the same output again and compare it with these files through `Support/Golden.cs`
(`Golden.Match`, `Golden.MatchPackets`, `Golden.MatchText`). During the server rework (`docs/refactor-plan.md`) they
prove that a structural commit did not change what goes on the wire.

- Layout: `Golden/<Area>/<case>.hex` (bytes) or `.txt` (text). One folder per area, so parallel work never edits the
  same golden.
- `.hex`: lines `OOOOOOOO  XX XX ...`, 16 bytes per line, offset first. Packet sequences have one block per packet,
  opened by `## packet <index>: <opcode>, <n> bytes`. Lines starting with `#` are notes and are not compared.
- `.txt`: compared line by line; leading `#` lines are notes.

## Recording

A normal test run never writes here: a missing golden fails. To record or re-record:

```bash
GOLDEN_RECORD=1 tools/refactor/buildq.sh test     # writes the goldens the tests ask for
git diff --stat LandmarkEmulator.Tests/Golden      # review: only what you meant to (re)record
tools/refactor/buildq.sh test                      # a normal run must now pass
```

Record only on a commit that has not changed product code, and commit the goldens on their own (a tests-only
commit). The one exception is the handler-table golden (`Handlers/`): it lists the zone attributes, not what the
server sends, so the commit that adds, moves or removes a model or a handler records its family's files in the same
commit (`Handlers/README.md`, docs/packets/recipe.md commit B). Five earlier commits did not and fail that one test
(`tools/refactor/known-red-commits.txt`).

A golden test runs in a deterministic world (`new FakeWorld(deterministic: true)`: a manual clock, seeded random
numbers and every module's run-time statics reset; `docs/refactor-plan.md`, step 1a-det), so its output cannot
depend on the time or on what ran before it. Prove that before freezing a new golden: record it, then run the tests in
the other order; both must pass with the same files.

```bash
GOLDEN_RECORD=1 TEST_FILTER=MyGolden tools/refactor/buildq.sh test   # record (forward order)
TEST_ORDER=reverse tools/refactor/buildq.sh test                     # whole suite in reverse: must pass, no diff
git status --short LandmarkEmulator.Tests/Golden                     # nothing changed by the second run
```

A golden that differs after a structural change means that change altered behaviour: fix the change, do not
re-record. A deliberate layout fix (traced in the client first) is its own commit and re-records the goldens it moves.

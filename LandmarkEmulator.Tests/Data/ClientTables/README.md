# Client-table fixtures

Synthetic client tables for the tests of the typed client-table reader (`ClientTable<T>`, step S10 of
docs/refactor-plan.md, "Static data"): the header shapes of the client's `Resources/*.txt` tables (their column
names), with made-up values. Never a copy of a client file.

- `core/`: the core's fixtures (`Definitions/Library/GameTablesTests`, the shared `GameTables` facade).
- `<lane>/`: a lane's own fixtures (only that lane adds or changes them: `tools/refactor/lane_check.py`, LANE_NAMED).
  Every file under this folder is copied to the test output (`LandmarkEmulator.Tests.csproj`); a test reads one with
  `ClientTableFixtures.Folder("<lane>")` (Support/ClientTableFixtures.cs), e.g.
  `ClientTable<MyRow>.Load(ClientTableFixtures.Folder("L5"), "MyTable.txt")`.

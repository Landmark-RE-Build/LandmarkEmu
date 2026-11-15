# Lane L6 client-table fixtures

Synthetic client tables (the column names of the client's `Resources/*.txt` tables, made-up values; never a copy of a
client file) for `Rules/GamesClientTableTests.cs`: the Games module's readers moved to `ClientTable<T>` in step S10 of
docs/refactor-plan.md ("Static data") give the rows the positional readers before them gave.

- `Ig*.txt`, `RefIgGeneralSettingsTypes.txt`: the site games' rule sets, rules, rule types and parameters, general
  settings and prop roles (Game/Games/InstancedGames.Editor.cs, .Rework.cs, .Rules.cs).
- `PropCategoryGroup.txt`, `PropCategoryPropMap.txt`: the creature props of the story tools (Game/Games/StoryTools.Kinds.cs,
  category 98 "Creatures" and its sub-categories).

Each table has the cases a reader can differ on: a comment line, a blank line, a short row, an unreadable or empty
cell, spaces around a number, a repeated id. The tests also run under a comma-decimal machine culture (de-DE).

# L9 client-table fixtures

Synthetic tables of the Combat lane (L9) for `Rules/CombatClientTableTests.cs` (step S10 of docs/refactor-plan.md,
"Static data"): the client's column names with made-up values, never a copy of a client file. Each file holds the
cases the old positional reader and the typed reader must agree on: comment and blank lines, short rows (a row that
ends before a column the code reads), unreadable, empty, spaced and signed numbers, and repeated ids.

| File | Read by |
|---|---|
| `CharacterStatDefinitions.txt` | `CharacterStats.RemoteIds` (SEND_TO_REMOTE_CLIENT flags: "1", " 1 ", "01", "true", a missing cell) |
| `CalculatedStatDefinitions.txt` | `StatNames.NameText` (NAME_ID; the first row of a repeated id, after a short row of the same id) |
| `AbilityParameterDefinitions.txt` | `WeaponCombat.RowDamage` (the StatMultiplier rows: TYPE_NAME, PARAM_1-3; unreadable and missing ids read as 0) |
| `ProjectileDefinitions.txt` | `WeaponCombat.ProjectileSpeed` (SPEED; a later row of the same id wins) |
| `InputActionGroupEntries.txt` | `WeaponAttacks.KindOf` (TRIGGER_ID, ACTION_TYPE, ACTION_ID, DISPLAY_ON_TOOLTIP; rows that end before the tooltip flag read it as 0) |
| `WeaponAnimationClasses.txt` | `WeaponAttacks.ClassOf` (a model file named twice in another case: the later class wins) |
| `AnimationSelection.txt`, `AnimationSelectionVariables.txt` | `WeaponAttacks.LoadClassAnimations` (Enter / Release pairs, one-shots, channelled and playback-speed rows, input-action override rows, attack times) |
| `DynamicInputActionSystems.txt`, `DesignBased*.txt` (+ `InputActionGroupEntries.txt`) | `WeaponInputs.Load` (a small state machine per input system: start states, transitions back to a seen state, rules of another type, short rows that read 0 and an unreadable id that reads 0) |

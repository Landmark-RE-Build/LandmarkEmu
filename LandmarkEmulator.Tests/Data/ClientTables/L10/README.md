# Lane L10's client-table fixtures

Synthetic tables (made-up values in the client's header shapes, never a copy of a client file) for lane L10's tests.

- `Parlor/`: the Crimson Parlor's tables (Characters/Barbershop.cs): slot costs, option and tint multipliers, an option
  equality, the creation options (one of them locked) and a race 2 / gender 1 creation preset with its selection. Read
  as the game data folder by `Packets/Characters/BarbershopGoldenTests` (the Shop cases), so a purchase reaches its
  answer.
- `ParlorTables/`: the same seven tables with the cases a reader can differ on (rows too short for a column, a row
  without the trailing '^', cells that are no number, a negative id, spaced cells, repeated keys, comment and blank
  lines). Read by `Rules/BarbershopTableTests`, which compares the Parlor's typed readers (step S10) with the replaced
  index-based ones.
- `Resources/`: Resources.txt with Life rows and the cases a reader can differ on (other names and types, maxima at and
  outside the limits, cells that are no number, a short row, a row without the trailing '^', a spaced cell, equal
  maxima, comment and blank lines). Read by `Rules/CreatureLifeRowTableTests` (the creature health bar's Life rows,
  step S10).

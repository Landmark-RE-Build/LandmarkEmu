# Server subs: the lanes' allow-lists of real zone subs

`ZoneRegistryTests.ProtocolRegistry_Builds_AndItsTablesAreTheAttributes` accepts a new-form model
(`[ZoneMessage(ZoneBase.X, sub, direction)]`) at a sub of a family the client's id table lists only when the client
knows that place: a sub of the client's id table (`../packet_ids_695.tsv`), a row of the 0.695 sub table
(`../client-subs-695.tsv`, coverage, id-table and server rows, any direction), or a row here. List a sub here only
when it is real (the server sends or reads it) and neither table names it.

- One file per lane, `<lane>.tsv`, created and edited only by that lane (`tools/refactor/lane_check.py`, LANE_NAMED).
- Columns, tab-separated, with this header line: `base	sub	dir	evidence`
  - `base`, `sub`: hex with `0x` and upper-case digits (`0xF9`, `0x10`);
  - `dir`: `C>S` (the client sends it, the server reads it) or `S>C` (the server sends it);
  - `evidence`: the server's site that sends or reads it (file and method), so a reviewer can check it.
- Only for a base the lane owns a row of (`tools/refactor/packet-owners.tsv` or its `packet-owners.d/<lane>.tsv`).
  Add the packet-owner row for the sub in the same commit when the main table has none.
- `ZoneRegistryTests.ServerSubs_AreRealSubsOnlyTheirLaneAdds` refuses a row the client tables already know (it is not
  needed), a row listed twice, a row of a family the id table does not list (no list is needed there) and a row of a
  base its lane owns no row of.
- A sub the client's tables lack but the 0.695 client really has belongs in `../client-subs-695.tsv` instead (a core
  change: it changes what the sub sweep feeds, so the sweep golden is re-recorded with it).

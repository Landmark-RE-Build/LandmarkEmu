# Lane L8's client-table fixtures

Synthetic tables (made-up values in the client's header shapes, never a copy of a client file) for
`Rules/StoreClientTableRuleTests`, which copies them into its game data folder and checks that the reader Store had
before step S10 (the untyped row reader, columns by position) and its `ClientTable<T>` reader give the same decoration
groups. The files mix the cases a reader can differ on: comment and blank lines, a short row, an unreadable or padded
cell, a repeated id, a category inside an unnamed or unknown parent.

- `PropCategory.txt`, `PropCategoryGroup.txt`, `PropCategoryPropMap.txt`: Economy/Store.cs (Everything, the prop
  categories of the store's Decorations section).

# UpdateGuildTag 0xDF goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L1b) and is kept with its files; it is named `README.L1b.md` (not `README.md`)
so the index test finds its lane by the name while tools/refactor/lanes.tsv does not list the new folder yet.

| Files | Test | What they record |
|---|---|---|
| `World-<case>-<who>.hex` | `Packets/Social/UpdateGuildTagGoldenTests` | GuildTags.Changed: the tag {u64 character, str tag} to the member, a player on its landscape and one on another landscape, for a character in a guild ("Joined"), in none ("Left") and not online here ("Offline"). |

# Achievement 0x92 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L4) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Initial.txt` | `Packets/Progression/AchievementGoldenTests` | the per-character Initialize list (sub 3) and TrackerInitialize (sub 0x0B) of a fresh character and of one with progress, each packet pinned by its length and SHA-256 (the list is about 380 KB). |
| `World-Progress.hex`, `World-Add.hex`, `World-Announce-*.hex`, the other `World-*` | the same | objective progress (subs 6, 7, 8, 4), a goal tier added (sub 2), the GlobalAnnounce (sub 0x0F), TrackerUpdate requests (sub 0x0C) fed through the receive path. |

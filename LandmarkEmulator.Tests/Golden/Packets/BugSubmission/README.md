# BugSubmission 0x55 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L2) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.txt` | `Packets/Sites/ReportsGoldenTests` | what `Game/Operations/Reports` keeps for a bug report (AddBug, sub 1) fed through the receive path: the report files written (their header's date masked) and the packets sent (none); with an XML document, none, two, a forged length, an empty and an over-long body, another sub, no sub, and the rate limit. |

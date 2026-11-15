# ClaimReportSubmission 0x56 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L2) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.txt` | `Packets/Sites/ReportsGoldenTests` | what `Game/Operations/Reports` keeps for a build site report (AddReport, sub 1) fed through the receive path: the report files written (their header's date masked, the site the reporter stands on) and the packets sent (none); on a site, off every site, an empty body and another sub. |

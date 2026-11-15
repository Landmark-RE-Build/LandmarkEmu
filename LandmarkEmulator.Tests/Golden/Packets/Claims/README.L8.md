# Claims 0x41 / 0x18 (the L8 slice; files `L8-*`) goldens

Recorded on the unchanged server code before the sub moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L8) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `L8-World-Request-*.hex` | `Packets/Economy/ContestEntryGoldenTests` | SubmitContestEntry 0x41 fed through the receive path with the in-process commerce back end (`Game/Economy/Contests`): empty, short, a missing site, another player's site, an own site not in the gallery, an unknown contest, a contest past its entries (plain, with screenshots, with a screenshot list that ends early), trailing bytes, a contest longer than the body; each refusal is a SubmitContestEntryResults 0x18. |
| `L8-World-RemoteAway.hex` | `Packets/Economy/ContestEntryGoldenTests` | The world's own SubmitContestEntryResults 0x18 refusal while the commerce service is unreachable (`Game/WorldChannel/RemoteCommerceService`), and a short body it drops. |

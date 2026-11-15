# Rating 0xA7 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L8) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.hex` | `Packets/Economy/RatingGoldenTests` | what the player is sent for each RatingBase request fed through the receive path: RequestContests (0x1D → 0x1E), AddVote (8 → VoteReply 0x12 and the chat line; "Claims", "Contests", another category, a non-number, short), CanVoteRequest (0x18 → 0x19; a site, none, short), an unhandled sub, an empty body. |

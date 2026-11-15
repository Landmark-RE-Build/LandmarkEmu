# ClientMembershipActivation 0x66 (and PlayerUpdate 0x35) goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L4) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Tell-A.hex` / `World-Tell-B.hex`, `MemberStatus.hex` | `Packets/Progression/MembershipGoldenTests` | a membership change for the player (A, 0x66) and an observer (B, PlayerUpdate 0x35 when member-or-not changes); the 0x35 body as `Membership.MemberStatus` builds it. |

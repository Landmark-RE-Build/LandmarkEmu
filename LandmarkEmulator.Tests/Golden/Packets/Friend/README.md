# Friend 0x4D goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L1a) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-*.hex` | `Packets/Families/FriendGoldenTests` | the world's list on entry, the AddFriendRequest answers (Command 0x1E sub 0x10), the Friend Invite popup (Command 0x1E sub 0x13), the friends-on-the-map answers (sub 5). |
| `Social-<character>.hex` | the same | the social service end to end (loopback hub, in-memory store), with a barrier line after each case. |

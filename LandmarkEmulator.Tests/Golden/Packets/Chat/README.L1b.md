# Chat 0x13 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L1b) and is kept with its files; it is named `README.L1b.md` (not `README.md`)
so the index test finds its lane by the name.

| Files | Test | What they record |
|---|---|---|
| `World-<script>.txt` | `Packets/Social/ChatGoldenTests` | The world's chat and chat rooms (the in-process social service) for four players, every request fed through the receive path: `Lines` (say, shout, emote, party, tells, guild, officer, public channels, server-only channels, empty and over-long lines, rich text, the flood guard), `Rooms` (join, leave, passwords, every refusal, the room cap, room lines), `Malformed` (empty, short and unreadable bodies, unknown subs). Each step, then what each player was sent. |
| `Direct.txt` | same | A creature's say line and a System channel line, called directly. |
| `Remote-Offline.txt` | same | The zone's part of a remote social service that cannot be reached: room requests and routed lines. |
| `Social-Session.txt` | same | The social service's chat (SocialServer/ChatService.cs) on a loopback port, two characters on one world link: tells, routed channels, General, rooms, unreadable requests. |

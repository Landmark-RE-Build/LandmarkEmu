# Guild 0x83 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L1b) and is kept with its files; it is named `README.L1b.md` (not `README.md`)
so the index test finds its lane by the name.

| Files | Test | What they record |
|---|---|---|
| `World-Session.txt` | `Packets/Social/GuildGoldenTests` | The world's guilds (the in-process social service) for three players, every request fed through the receive path: create (bad names, taken, already in a guild), invitations (by name, by guid, accept, decline, revoke), MOTD, description, app data, rank edits, rank changes and the leadership transfer, guild chat mutes, kicks, quitting, a relog, disbanding, unknown subs. Each step, then what each player was sent. |
| `World-Malformed.txt` | same | Empty, short and unreadable bodies of every sub and unknown subs, from a guild leader. |
| `Social-Session.txt` | same | The same script on the social service (SocialServer/GuildService.cs) on a loopback port, three characters on one world link; the service's clock readings masked. |

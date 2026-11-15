# Mail 0xF8 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L1b) and is kept with its files; it is named `README.L1b.md` (not `README.md`)
so the index test finds its lane by the name while tools/refactor/lanes.tsv does not list the new folder yet.

| Files | Test | What they record |
|---|---|---|
| `World-<case>.hex` | `Packets/Social/MailGoldenTests` | The world's own mailboxes (the in-process social service) on the empty character database, fed through the receive path: the inbox, read / delete / take of a message that is not there, every compose refusal the zone decides (no name, unknown name, the Feedback button's guid, too many attachments, a bad attachment type, cash on delivery alone, coins, no attachment count, the name caps), attach to compose with each outcome, an unknown sub, and short, empty and over-long bodies. What the player was sent. |
| `Direct-<case>.hex` | `Packets/Social/MailGoldenTests` | Builders no request reaches on that database, called directly: the mailbox prop's EnableWindow, the reading window with an item, coins and cash on delivery, a failed read, and the compose answers that carry a name. |
| `Remote-<Offline or Online>-<case>.txt` | `Packets/Social/MailGoldenTests` | The zone's part of a remote mailbox (RemoteMail), without and with a connection to the social service: the messages to the service (the compose's ComposeRequestStage2, its token left out), the requests handed on, and the packets the player was sent. |
| `Social-Session.hex` | `Packets/Social/MailGoldenTests` | The social service's mailboxes (SocialHub on a loopback port, one character with a seeded inbox): the inbox, deletes, takes (cash on delivery unpaid, unknown mail and attachment, a hand-over the zone answers), a read, composes (refused, stored, sent again, to oneself) and a system mail, each followed by the barrier's DeleteMsgResponse. |

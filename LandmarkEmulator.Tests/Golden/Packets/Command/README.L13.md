# Command 0x1E goldens (lane L13)

Recorded on the unchanged server code before each sub group of the family moved onto its models
(docs/packets/recipe.md, commit A). A structural commit leaves every file here unchanged; `../../README.md` has the
format and how to re-record. This README belongs to the folder's lane (L13) and is kept with its `L13-*` files; it is
named `README.L13.md` (not `README.md`) so the index test finds its lane by the name.

| Files | Test | What they record |
|---|---|---|
| `L13-Social-*.hex`, `L13-Social-Channels.txt` | `Packets/CommandGoldenTests` | The social subs: the /who answer (WhoReply 0x02), chat bubble colours (0x15) as the sender and the zone see them and on entry, /random (0x5B) as the roller and a player in range see it, the public channel switches (0x22 / 0x23, membership only), friend removal and answers with nothing waiting (0x12 / 0x14, empty database). |
| `L13-Items-*.hex` | `Packets/CommandGoldenTests` | The interaction / item subs: InteractRequest (0x09), SelectPlayer (0x16), FreeInteractionNpc (0x17), BuilderMode (0x5A) and InteractionItem (0x4C, the Build Site Flag's InteractionClaim 0x4D answer) fed through the receive path; ItemDefinitionRequest (0x49) and its ItemDefinitionReply (0x4A); InteractionVault (0x50) when a vault prop is used; InteractionRunClientLua (0x53). |
| `L13-Session-*.hex` | `Packets/CommandGoldenTests` | The session / command subs: RequestPlayerPositions (0x24) and its reply (0x25); AFK (0x3B) as the player and a player in the same zone see it, with HexPermissions (0x34) and ReportRendererDump (0x3F), which send nothing; CommandList (0x44) with AddWorldCommand / AddZoneCommand (0x45 / 0x46), StringCommand (0x43) and ExecuteCommand (0x47) fed through the receive path; the teleport requests TeleportToLocation (0x51), TeleportToLocationEx (0x52) and TeleportManagedToLocation (0x3F6) from a player and from an admin. |
| `L13-Admin-*.hex` | `Packets/CommandGoldenTests` | The admin subs (AdminCommands, its Items and Monitor parts): /goto, /goto waypoint, /target, /hideme, /runspeed, /gametime, /clienttime, /prop, DeleteAllProps, /vehicle, /setmodel, /ammo, /weaponset, /placedeffect, free-fly hide, /friend forceadd / remove, /profile, the /item subs, grief admin and the admin monitor requests, with well-formed, short and part-short bodies, from an admin and from a player (refused by the gate), as the sender (Ana) and a player in the same zone (Ben) see it. |

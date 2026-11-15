# Packet goldens: the folders of lane L11

Lane L11's part of the index of `Golden/Packets/` (`README.md` there says how the index works). Only lane L11 adds or
changes this file (`tools/refactor/lane_check.py`); `Harness/GoldenFolderTests` checks that it lists every folder
README the lane owns and nothing else.

| Folder | What it holds (its README) |
|---|---|
| [`ClientUpdate/`](ClientUpdate/README.L11.md) | ClientUpdate 0x29 (the L11 slice; files `L11-*`) |
| [`LoginQueueStatus/`](LoginQueueStatus/README.L11.md) | LoginQueueStatus 0xE0 (the travel queue) |
| [`PlayerUpdate/`](PlayerUpdate/README.L11.md) | PlayerUpdate 0x26 (the L11 slice; files `L11-*`) |
| [`SendZoneDetails/`](SendZoneDetails/README.L11.md) | SendZoneDetails 0x2E (and the re-zone order) |
| [`Teleport/`](Teleport/README.L11.md) | TeleportBase 0xFC |
| [`WarpNetwork/`](WarpNetwork/README.L11.md) | WarpNetwork 0x113 |
| [`ZoneSafeTeleportRequest/`](ZoneSafeTeleportRequest/README.L11.md) | ZoneSafeTeleportRequest 0x7C |

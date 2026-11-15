# Packet goldens: the folders of lane L4

Lane L4's part of the index of `Golden/Packets/` (`README.md` there says how the index works). Only lane L4 adds or
changes this file (`tools/refactor/lane_check.py`); `Harness/GoldenFolderTests` checks that it lists every folder
README the lane owns and nothing else.

| Folder | What it holds (its README) |
|---|---|
| [`Achievement/`](Achievement/README.md) | Achievement 0x92 |
| [`ClientMembershipActivation/`](ClientMembershipActivation/README.md) | ClientMembershipActivation 0x66 (and PlayerUpdate 0x35) |
| [`FirstTimeEvent/`](FirstTimeEvent/README.md) | FirstTimeEvent 0x6D |
| [`PlayerTitle/`](PlayerTitle/README.md) | PlayerTitle 0x94 (and PlayerUpdate 0x1C) |

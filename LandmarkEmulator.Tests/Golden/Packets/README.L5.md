# Packet goldens: the folders of lane L5

Lane L5's part of the index of `Golden/Packets/` (`README.md` there says how the index works). Only lane L5 adds or
changes this file (`tools/refactor/lane_check.py`); `Harness/GoldenFolderTests` checks that it lists every folder
README the lane owns and nothing else.

| Folder | What it holds (its README) |
|---|---|
| [`ActionManager/`](ActionManager/README.md) | ActionManager 0x9A |
| [`CharacterCustomization/`](CharacterCustomization/README.md) | CharacterCustomization 0x11C |
| [`ClientUpdate/`](ClientUpdate/README.L5.md) | ClientUpdate 0x29 (the L5 slice; files `L5-*`) |
| [`Gathering/`](Gathering/README.L5.md) | Gathering's harvest failure in Ability 0x27 (the L5 slice; files `L5-*`) |
| [`Inventory/`](Inventory/README.md) | Inventory 0x2D |
| [`KnownProp/`](KnownProp/README.md) | KnownProp 0x115 |
| [`Recipe/`](Recipe/README.md) | Recipe 0x42 |

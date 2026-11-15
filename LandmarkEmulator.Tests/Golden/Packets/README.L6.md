# Packet goldens: the folders of lane L6

Lane L6's part of the index of `Golden/Packets/` (`README.md` there says how the index works). Only lane L6 adds or
changes this file (`tools/refactor/lane_check.py`); `Harness/GoldenFolderTests` checks that it lists every folder
README the lane owns and nothing else.

| Folder | What it holds (its README) |
|---|---|
| [`AreaDefinition/`](AreaDefinition/README.md) | AreaDefinition 0xEA |
| [`GameScripting/`](GameScripting/README.md) | GameScripting 0x111 |
| [`InstancedGame/`](InstancedGame/README.md) | InstancedGame 0x10D |
| [`UpdatePropInteractionState/`](UpdatePropInteractionState/README.L6.md) | UpdatePropInteractionState 0xFD (the L6 slice; files `L6-*`: the story tools' prop states) |

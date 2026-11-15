# Packet goldens: the folders of lane L3

Lane L3's part of the index of `Golden/Packets/` (`README.md` there says how the index works). Only lane L3 adds or
changes this file (`tools/refactor/lane_check.py`); `Harness/GoldenFolderTests` checks that it lists every folder
README the lane owns and nothing else.

| Folder | What it holds (its README) |
|---|---|
| [`Chest/`](Chest/README.md) | Chest 0xFF |
| [`Claims/`](Claims/README.L3.md) | Claims 0x61 (the L3 slice; files `L3-*`) |
| [`LootPinata/`](LootPinata/README.md) | LootPinata 0xFB |
| [`PlayerUpdate/`](PlayerUpdate/README.L3.md) | PlayerUpdate 0x26 (the L3 slice; files `L3-*`) |
| [`Prop/`](Prop/README.md) | Prop 0xED |
| [`UpdatePropInteractionState/`](UpdatePropInteractionState/README.md) | UpdatePropInteractionState 0xFD |

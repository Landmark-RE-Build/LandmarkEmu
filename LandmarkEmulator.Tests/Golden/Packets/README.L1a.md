# Packet goldens: the folders of lane L1a

Lane L1a's part of the index of `Golden/Packets/` (`README.md` there says how the index works). Only lane L1a adds or
changes this file (`tools/refactor/lane_check.py`); `Harness/GoldenFolderTests` checks that it lists every folder
README the lane owns and nothing else.

| Folder | What it holds (its README) |
|---|---|
| [`Friend/`](Friend/README.md) | Friend 0x4D |
| [`Groups/`](Groups/README.md) | Groups 0x2B |
| [`Ignore/`](Ignore/README.md) | Ignore 0x72 (W0.7, the second pilot family) |

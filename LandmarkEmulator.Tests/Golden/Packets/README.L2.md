# Packet goldens: the folders of lane L2

Lane L2's part of the index of `Golden/Packets/` (`README.md` there says how the index works). Only lane L2 adds or
changes this file (`tools/refactor/lane_check.py`); `Harness/GoldenFolderTests` checks that it lists every folder
README the lane owns and nothing else.

| Folder | What it holds (its README) |
|---|---|
| [`BugSubmission/`](BugSubmission/README.md) | BugSubmission 0x55 |
| [`ClaimReportSubmission/`](ClaimReportSubmission/README.md) | ClaimReportSubmission 0x56 |
| [`Claims/`](Claims/README.L2.md) | Claims 0xF9 (the L2 slice; files `L2-*`) |

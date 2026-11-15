# tools/refactor/split-maps

The `SplitPartial` maps of the partial-class splits of the server rework (step M3, `docs/refactor-plan.md`, "Partial
files and the size guard"), one `<Class>.json` per split class, committed with the split they produced. They record
which members went to which part file and why the part exists (its header), so a split can be re-run or checked
after a sync merge:

```bash
tools/refactor/buildq.sh tool SplitPartial tools/refactor/split-maps/<Class>.json --dry-run
```

After the split is committed, a re-run is refused (the part files exist and the members have moved); that is
expected. The map format is described in `tools/refactor/README.md` ("SplitPartial").

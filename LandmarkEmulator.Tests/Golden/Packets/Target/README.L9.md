# Target 0xB5 goldens (the L9 slice)

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to lane L9 and lists its `L9-*` files.

| Files | Test | What they record |
|---|---|---|
| `L9-World-Request-<case>.hex` | `Packets/Combat/TargetGoldenTests` | what the player is sent for each TargetBase request fed through the receive path: RequestSetTarget 2 → SetTarget 6 (a kept slot, a high slot, short, long), RequestRemoveTarget 3 → RemoveTarget 7 (after a set, an empty slot, short), RequestRemoveAllTargets 4, an unhandled sub, an empty body. |
| `L9-World-HarvestSlot.hex` | `Packets/Combat/TargetGoldenTests` | the SetTarget body (sub included) the gathering nodes write for the harvest slot (lane L5's site, Gathering.Health.cs, on the `TargetSetTarget` model since wave D1; the byte builder `Gathering.SetTargetBody` is deleted). |

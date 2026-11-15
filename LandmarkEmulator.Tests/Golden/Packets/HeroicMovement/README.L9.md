# HeroicMovement 0x105 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L9) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.hex` | `Packets/Combat/HeroicMovementGoldenTests` | what a viewer in range (then the sender) is sent for each HeroicMovement packet the sender's client sends: FireGrapplingHook 1 and TerminateGrappleHookEffects 4 relayed, SetHeroicMovement 2 on / off / without its bool, SwimmingUpdate 3 quantised (with the heights, short), the grapple pull 5, an unhandled sub, no guid, empty, and a viewer's catch-up with a swimmer. |

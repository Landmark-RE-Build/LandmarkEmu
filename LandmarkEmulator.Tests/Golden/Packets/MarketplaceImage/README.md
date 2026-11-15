# MarketplaceImage 0x107 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L7) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Requests.txt` | `Packets/Construction/MarketplaceImageGoldenTests` | what the sender is sent (nothing) for UploadRequest (1) cases: a site shot for a site the player does not own, a design shot of the wrong size, over the cap, with missing bytes, short, empty, and an unknown sub. |

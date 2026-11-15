# Template 0xF0 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L7) and is kept with its files.

A player's own designs are character-database rows, which the empty golden database cannot hold: the designs reached
here are a default Starter Castle piece (given a model in the starter cache for the test) and unknown designs.

| Files | Test | What they record |
|---|---|---|
| `World-List.hex` | `Packets/Construction/TemplateGoldenTests` | EnvironmentListResponse (2) at zone-in, with the one piece. |
| `World-Added.hex` | `Packets/Construction/TemplateGoldenTests` | SaveTemplateResponse (3) of the piece added and of a save refused (no materials). |
| `World-Updated.hex` | `Packets/Construction/TemplateGoldenTests` | UpdateTemplateResponse (0xC) of the piece (an unknown design sends nothing). |
| `World-Learned.hex` | `Packets/Construction/TemplateGoldenTests` | EnvironmentAddOwnershipResponse (0x11) with a name and without. |
| `World-Details.hex` | `Packets/Construction/TemplateGoldenTests` | EnvironmentInstanceDetailsResponse (0x13) of a placed unknown design and of the placed piece. |
| `World-Requests.txt` | `Packets/Construction/TemplateGoldenTests` | what the sender is sent for ListRequest (1), VoxelDataRequest (4), DeleteTemplate (6), rename (0xA), GetInstanceDetailsRequest (0x12), ExportToItemRequest (0x1B), the materials DataRequest (0x1D) and PurchaseMissing (0x1F): the piece, an unknown design, short and over-long bodies, unknown subs. |

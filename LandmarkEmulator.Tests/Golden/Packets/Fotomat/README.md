# Fotomat 0x98 goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to the folder's lane (L8) and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `World-Request-<case>.hex` | `Packets/Economy/FotomatGoldenTests` | FotomatBase 0x98 {i16 sub, ...} fed through the receive path with the in-process commerce back end: PortraitDataRequest 2 for a stored portrait (the PlayerImageData 3 answer), a kind with no image, another kind, no kind, a short character; GeneratePortraitRequest 1, PlayerImageData 3 from the client, an unhandled sub, one byte, an empty body. |
| `World-Send.hex` | the same | Portraits.Send and the in-process commerce seam's PortraitSend for stored images, then the commerce client while the service is unreachable (nothing). |
| `Commerce-Builders.hex` | the same | The PlayerImageData packets the commerce service builds (CommerceServer ClientPackets). |

# CharacterCustomization 0x11C (the L10 slice; files `L10-*`) goldens

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to lane L10 and is kept with its files.

| Files | Test | What they record |
|---|---|---|
| `L10-World-Request-<case>.hex`, `L10-World-Request-<case>-Observer.hex` | `Packets/Characters/BarbershopGoldenTests` | CharacterCustomizationBase 0x11C fed through the receive path: what the buyer and another player on the landscape are sent (EquippedAttachmentReply sub 4, PlayerUpdate 0x26 sub 0x1B CustomizationChange, the refusal lines); the attachment request (also empty and over-long), PlayerSet for the buyer (0.589 and 0.695 bodies), for another character, with too many slots, short, empty, and a sub the server does not handle. |
| `L10-World-Shop-<case>.hex`, `L10-World-Shop-<case>-Observer.hex` | `Packets/Characters/BarbershopGoldenTests` | The Parlor on the synthetic tables of `Data/ClientTables/L10/Parlor`: the attachment request for a buyer wearing a sword; PlayerSet paid (Lumens taken, PlayerUpdate 0x1B to both), without the Lumens, with a locked option, with an option that counts as the worn one, with a race change to a preset, with a race that has no preset. |

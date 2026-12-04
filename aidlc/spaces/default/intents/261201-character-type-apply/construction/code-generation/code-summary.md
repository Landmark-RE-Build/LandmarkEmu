# Code Summary — character-type-apply

## What changed

- **Auth create** stores `StartingOutfit` on the character: LoginUdp_10 uses `CreateGearSet.Normalize` (1–3 kept, else 0); LoginUdp_9 defaults to Western (1).
- **Character DB** exposes `CharacterModel.StartingOutfit` mapped to the existing `startingOutfit` column (migration already present).
- **World starter kit** grants CharCreateGear weapon + chest armour into equipped slots when outfit is 1–3, and places the weapon on action bar 0/0. Outfit 0 (pre-fix / unknown) keeps tools-only kit.

## How to verify in-game

1. Apply DB migrations if needed (`startingOutfit` on `character`).
2. Create three new characters, picking Western / Fantasy / Sci-fi.
3. On first zone-in: inventory shows the set’s weapon and chest armour equipped; weapon on hotbar 0.
4. Return to character select: portrait worn look matches the create choice.
5. An old character (outfit 0) should not suddenly receive create gear.

## Tests run

```text
dotnet run --project LandmarkEmulator.Tests -- StarterKitCharCreate
dotnet run --project LandmarkEmulator.Tests -- CharCreateGear
dotnet run --project LandmarkEmulator.Tests -- LoginModel
dotnet run --project LandmarkEmulator.Tests -- CharacterSelectAppearance
```

All selected tests passed.

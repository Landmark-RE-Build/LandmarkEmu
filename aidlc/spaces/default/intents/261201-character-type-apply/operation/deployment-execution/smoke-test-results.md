# Smoke Test Results — character-type-apply

## Mode [Q3:A]

Automated: container health + Auth migrate success + scoped create-gear unit tests.
Client create to zone-in to character-select checklist remains **manual** for the operator.

## Automated results

| Check | Result |
|-------|--------|
| db healthy | Pass |
| auth started after Character migrate | Pass |
| world healthy | Pass |
| CharCreateGear filter | 18 passed |
| StarterKitCharCreate filter | 12 passed |
| CharacterSelectAppearance filter | 4 passed (incl. create-weapon-on-select) |
| LoginModel filter | 6 passed |

## Manual client checklist (operator)

- [x] Create Western (1) — zone-in: weapon/armour equipped, weapon hotbar 0/0
- [x] Create Fantasy (2) — same for Fantasy ids
- [x] Create Sci-fi (3) — same for Sci-fi ids
- [x] Return to character select: worn look matches (incl. held create weapon after Esc/logout fix)
- [x] Pre-fix character (outfit 0): no new create gear

Operator confirmation 2026-12-04: “looks good now” after weapon-hold fix redeploy.

## Overall smoke (this stage)

**Pass** — automated and manual client criteria met.

## Trace to Construction

Automated filters match the scoped commands in `build-test-results` / unit-test-instructions from Build and Test.


# Requirements Analysis

## Sources

- Initial description: When a player first chooses a player, they choose one of three types. When they enter the game, this choice is not reflected in the inventory or the clothing they wear or when they return to the character select screen. [desc]
- Workflow-selected scope: bugfix [scope]
- `aidlc/spaces/default/codekb/LandMarkEmuTheLaw/business-overview.md` — create gear sets Western/Fantasy/Sci-fi and live grant behaviour
- `aidlc/spaces/default/codekb/LandMarkEmuTheLaw/architecture.md` — Auth create → World starter kit → character-select clothing path
- `aidlc/spaces/default/codekb/LandMarkEmuTheLaw/code-structure.md` — Auth/World/DB/test files for StartingOutfit and CharCreateGear
- Clarifying answers in `requirements-analysis-questions.md` [Q1]–[Q4]

## Intent analysis

Restore the Landmark character-create gear-set choice so that picking one of the three create types (Western / Fantasy / Sci-fi) is persisted and granted on first play. After enter-world and on return to character select, inventory and worn clothing must match that choice. Existing characters created before the fix stay as they are.

## Functional requirements

### FR1 — Persist create gear-set choice

The system shall persist the create-screen gear-set id (`StartingOutfit`, values 1–3 for Western / Fantasy / Sci-fi) when a character is created on the LoginUdp_10 path.

- **FR1.1** Auth shall save the gear-set id with the new character record (wire field already parsed; today it is dropped at `TODO: Add Outfit`).
- **FR1.2** The character model and EF mapping shall expose the persisted column so Auth and World can read it (migration `startingOutfit` already exists without a usable model property).
- **FR1.3** When a create payload has no gear-set id (LoginUdp_9 / omitted field), Auth shall default the stored gear set to Western (1) before grant. [Q4]

Acceptance (happy path):
Given a LoginUdp_10 create with StartingOutfit 2 (Fantasy),
When Auth completes create successfully,
Then the character row stores gear-set id 2.

Acceptance (default):
Given a create with no gear-set field,
When Auth completes create,
Then the character row stores gear-set id 1 (Western).

### FR2 — Grant matching starter weapon and armour

On first starter-kit grant for a newly created character, World shall grant the weapon and chest armour for that character’s persisted gear-set id using the existing CharCreateGear mapping.

- **FR2.1** `GiveStarterKit` (or equivalent first-kit path) shall grant CharCreateGear weapon and armour in addition to the existing tools/boots/hook kit.
- **FR2.2** Weapon and armour shall be equipped, and the weapon shall be placed on the hotbar per live mapping intent. [Q3]
- **FR2.3** Starter-kit grant remains once per character (`StarterKitGiven` / equivalent); empty inventory alone must not re-grant create gear.
- **FR2.4** Characters that already exist without a stored create gear-set choice shall not receive retroactive create gear; leave their current starter loadout unchanged. [Q2]

Acceptance (happy path):
Given a new character with stored gear-set Fantasy,
When they first receive the starter kit on World login,
Then inventory contains and equips Fantasy weapon id 3763 and armour id 1495, the weapon is on the hotbar, and tools/boots/hook remain granted as today.

Acceptance (no retroactive grant):
Given an existing character created before this fix,
When they log in again,
Then they do not receive a new CharCreateGear weapon/armour solely because of this fix.

### FR3 — Reflect choice in worn look and character select

After the create gear is granted and equipped, in-world worn clothing and the character-select worn attachments shall show the chosen set’s armour (and weapon as equipped), because select clothing is derived from equipped inventory items.

- **FR3.1** After first zone-in with a successful grant, the player’s equipped armour/weapon appearance shall match the chosen gear set.
- **FR3.2** When the player returns to character select, Auth’s select payload shall include worn attachments derived from those equipped Char_ items so the portrait matches the create choice.

Acceptance:
Given a character who created with Sci-fi and completed first starter grant,
When they view inventory / worn gear in world and later open character select,
Then Sci-fi armour (and equipped weapon) appear in both places.

### FR4 — Scope of “three types”

The three create “types” in this bugfix are only the three CharCreateGear sets (Western / Fantasy / Sci-fi weapon + chest armour). Race, gender, customisation, and other create fields that already work are out of this change set except where reading/persisting StartingOutfit requires them. [Q1]

## Non-functional requirements

### NFR1 — Regression safety

Existing unit/rule tests for CharCreateGear mapping, character-select appearance from equipped items, and StartingOutfit wire parse shall remain green. New or extended tests shall cover persist + default Western + starter grant/equip/hotbar for known sets.

### NFR2 — Localized blast radius

The fix shall stay on the Auth create/persist path, character DB model/mapping, and World starter-kit grant/hotbar path. No unrelated inventory or cosmetics redesign.

## Constraints

- Brownfield C# LandmarkEmu targeting client 0.695; reuse existing CharCreateGear ids and packet field rather than inventing new item ids.
- Character-select clothing continues to be derived from equipped inventory, not a separate cosmetic blob.
- Bugfix scope: no walking-skeleton ceremony beyond what the selected plan already runs.

## Assumptions

- Live CharCreateGearSetMapping equip/hotbar behaviour for the three known sets is correctly represented by CharCreateGear + the “equip + hotbar” choice in [Q3]; exact hotbar slot numbers follow the mapping table / existing helpers where present.
- “Leave existing characters unchanged” [Q2] means no backfill of `startingOutfit` and no late CharCreateGear grant for those characters, even if Q4 defaults apply only to new creates missing the field.

## Out of scope

- Retroactive gear or outfit assignment for characters created before this fix. [Q2]
- Redesign of race/gender/customisation create flows beyond gear-set persistence. [Q1]
- Full CharCreateGearSetMapping table import beyond the three known sets already coded in CharCreateGear.
- LaunchPad / LandmarkLocal UX changes unrelated to server grant/select appearance.

## Open questions

None remaining for this stage; open implementation detail (exact hotbar slot helper vs inline slot id) is deferred to Code Generation.

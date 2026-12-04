# Requirements Analysis Questions

Context: At character create the client offers three gear sets (Western / Fantasy / Sci-fi) as `StartingOutfit` 1–3. The wire field is parsed and a mapping helper exists, but Auth does not persist the choice and World’s starter kit does not grant the matching weapon/armour — so inventory, worn look, and character select never show the pick.

## Q1. [product owner] What the three “types” are

The create screen’s three choices should map to which in-game result?

A. The three create gear sets only: Western / Fantasy / Sci-fi weapon + chest armour from CharCreateGear
B. Those gear sets plus other create fields (race, gender, customisation) that already work — only the gear-set path is broken
C. Something else the client labels as a “type” (please say what)
X. Other (please specify)

[Answer]: A

## Q2. [product owner] Characters created before this fix

Existing characters were created while the gear-set choice was never saved. What should happen to them?

A. Leave them unchanged (tools/boots/hook starter only; no retroactive gear)
B. On next login, grant a default gear set (Western / set 1) if they still have no create gear
C. Do not invent a default; only newly created characters get the chosen set
X. Other (please specify)

[Answer]: A

## Q3. [developer] How the chosen gear should land in inventory

When the chosen gear set is granted on first starter-kit, how should items be placed?

A. Match live mapping intent: equip weapon and armour, and place the weapon on the hotbar where the table says
B. Equip weapon and armour only; do not change the hotbar
C. Put weapon and armour in the bag unequipped; player equips them
X. Other (please specify)

[Answer]: A

## Q4. [product owner] Create path with no gear-set field

Older LoginUdp_9 create payloads omit race/outfit. If a create arrives without a gear-set id, what should the server do?

A. Default to Western (gear set 1) and still grant that set’s items
B. Complete create with tools-only starter (no create weapon/armour)
C. Reject the create so the client must send a full LoginUdp_10 payload
X. Other (please specify)

[Answer]: A

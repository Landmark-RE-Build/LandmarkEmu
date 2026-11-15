# Ability 0x27 goldens (the L9 slice)

Recorded on the unchanged server code before the family moved onto its models (docs/packets/recipe.md, commit A). A
structural commit leaves every file here unchanged; `../../README.md` has the format and how to re-record. This
README belongs to lane L9 and lists its `L9-*` files (`README.md` lists the folder's older files).

| Files | Test | What they record |
|---|---|---|
| `L9-World-Cast-<case>.hex` | `Packets/Combat/AbilityGoldenTests` | the cast replies a caster is sent (CastSuccess 7, CastFail 6, AbilityEnd 5): a confirm, a tool swing, a weapon attack's Enter / Release, a charged release, a refusal, an unknown ability's cast fed through the receive path; the delayed sends after 5 s. |
| `L9-World-CasterInfo-<case>.hex` | `Packets/Combat/AbilityGoldenTests` | CasterInfoReply 3 for a CasterInfoRequest 2 (captured 1098, 326, travel 185, a weapon combo id, an unknown id) and the unasked travel / friend-teleport replies. |
| `L9-World-Buffs-<case>.hex` | `Packets/Combat/AbilityGoldenTests` | EffectEnd 0xD, EffectStart 0xC, EffectInitialized 0x1C of the buff bar and the client effects, the effect list a zone load asks for (0x16), the buff bar's cancel (0x1E). |
| `L9-World-Block-<case>.hex` | `Packets/Combat/AbilityGoldenTests` | what a viewer is sent for a block stance: introduced, refreshed, ended. |
| `L9-Model-CastContinue.hex` | `Packets/Combat/AbilityGoldenTests` | a CastContinue 8 body. |
| `L9-World-Request-<case>.hex` | `Packets/Combat/AbilityGoldenTests` | what the player is sent for DefaultInfoRequest 0x13, DelayedTargetInfo 0x17, CollisionReport 0x18 (full, short), AbilityLanding 0x1D (full, short), ClientTargeterEnd 0x23, ClientTargeterFindTarget 0x24, FinishChargedCast 0xE, CancelCast 0xF. |

# Rollback Runbook — character-type-apply

## Triggers

Roll back when any of the following happen after recreate:

- `auth` or `world` unhealthy / crash-looping after `compose up -d --build`
- Auth logs Character migration failure (deploy gate failed) [Q3:A]
- Smoke fails: create gear set not in inventory/worn look/character select for a new Western/Fantasy/Sci-fi character
- Unexpected grant to pre-fix characters (outfit 0 should stay tools-only)

## Rollback procedure [Q5:A]

1. Note the bad commit SHA and capture `docker compose logs auth world` (and Auth migrate lines).
2. Check out the last known-good revision (commit before this bugfix, or prior tagged good state).
3. From repo root: `docker compose up -d --build` (or `start.bat -Update`).
4. Confirm Auth and World healthy.
5. Re-run a quick create smoke on the rolled-back build if players are active.
6. **Do not** drop or revert the `startingOutfit` column — it is safe to leave; old binaries ignore or default it.

## What not to do

- Do not restore a full DB snapshot for this failure class unless data corruption is proven (not the default rollback) [Q5:A ≠ C].
- Do not invent an image-tag flip path that this stack does not already use [Q5:A ≠ B].

## Data notes

- Characters created on the bad build may already have StartingOutfit + gear; leaving them is fine unless operators choose otherwise.
- Characters created only after rollback behave as on the previous build (no create-gear grant if that build lacked the fix).

## Escalation

If recreate to last-good still fails to start Auth/World, treat as host/Docker/DB outage: check Docker Desktop, `.env`, `db` health, disk space — outside this bugfix's code path.

# Deployment Strategy — character-type-apply

## Chosen strategy

**Recreate** on a single Docker Compose stack [Q2:A]: rebuild images from the checked-out source and recreate `auth` / `world` containers. MariaDB (`db`) keeps its volume; no blue/green or rolling dual-version player cutover.

## Why this fits

- One host, one stack — compose `--build` already replaces containers atomically from the operator's point of view.
- Auth and World must share the new StartingOutfit / CharCreateGear code; mixed old Auth + new World (or the reverse) is unsafe for create → grant.
- Short downtime during recreate is acceptable for this private/local LandmarkEmu deploy [Q1:A][Q4:A].

## Cutover sequence

1. Checkout the release commit on the host.
2. `docker compose up -d --build` (or `start.bat -Update`).
3. Compose recreates changed services; `db` stays up with data.
4. Auth starts → applies Character EF migrations (including `startingOutfit` if not already present) [Q3:A].
5. World starts after dependencies; first starter-kit grant uses persisted outfit for new characters.
6. Smoke: new creates for sets 1–3 show gear; pre-fix outfit-0 characters unchanged.

## Compatibility notes

- DB: additive `startingOutfit` column (default 0) — forward-compatible; leave column in place on rollback [Q5:A].
- Clients: no LaunchPad/client patch required for this server-side grant fix.
- No feature-flag ramp [Q6:A].

## Out of scope

- Multi-region, canary percentage, or ALB traffic shift
- Separate staging → prod promotion chain

# CD Configuration — character-type-apply

## Scope

Brownfield bugfix deploy for StartingOutfit persist + CharCreateGear grant. CI Pipeline / Infrastructure Design stages were skipped; this config uses the repo's existing Docker CD path only.

## Target environment

| Item | Value |
|------|-------|
| Host | This machine's LandmarkEmu Docker stack [Q1:A] |
| Entry | `start.bat -Update` or `docker compose up -d --build` from the repo root |
| Settings | Existing `.env` (`GAME_DIR`, DB passwords, ports) — no new env vars for this bugfix [Q6:A] |
| Services rebuilt | `auth`, `world` (and any other images the compose build graph rebuilds); `db` volume retained |

## Artifact / version identity

- Source branch: `feature/character-type-apply` (or the commit merged for this fix)
- Images: compose-built `landmarkemu-*` images from the Dockerfile targets for auth/world
- No separate registry promotion for this stack

## Pipeline steps (manual continuous delivery)

1. Confirm Build and Test approved for this intent (already done; NFR1 suite residual accepted).
2. Ensure Docker Desktop is running.
3. From repo root, with the intended commit checked out:
   - `start.bat -Update`, or
   - `docker compose up -d --build`
4. Wait until `auth` and `world` are healthy / logging normally (`docker compose ps`, `docker compose logs -f auth world`).
5. Migration gate [Q3:A]: Auth's `HostedService` runs `Migrate(DatabaseType.Character)` on start. If Auth exits or logs a migration failure, treat the deploy as failed — do not proceed to smoke.
6. No second human approval before players use the stack [Q4:A].
7. Run Deployment Execution smoke (create Western/Fantasy/Sci-fi → zone-in gear; outfit-0 character unchanged).

## Promotion matrix

| Tier | Gate | Action |
|------|------|--------|
| Local Docker (this host) | Build and Test approved | Recreate via compose rebuild [Q2:A] |
| Staging / multi-host prod | N/A for this bugfix | Not in scope [Q1/Q4] |

## Feature flags

None. Create-gear behaviour is live when this Auth/World build is running [Q6:A].

## Upstream gaps (expected)

`ci-config`, `quality-gates`, `infrastructure-specification`, and `cicd-pipeline` artifacts are absent (stages SKIP). Design is grounded in `docker-compose.yml`, `start.ps1`, `docs/docker.md`, and Auth migrate-on-start.

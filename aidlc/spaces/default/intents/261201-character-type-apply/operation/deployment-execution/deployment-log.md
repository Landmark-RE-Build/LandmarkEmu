# Deployment Log — character-type-apply

## Identity

- **Branch**: feature/character-type-apply
- **Commit**: e38f5e6
- **When**: 2026-12-04 (local)
- **Answers**: Q1=A run now; Q2=B retry Auth once if needed; Q3=A automated smoke; Q4=A window open

## Pre-checks

- Docker Engine available
- `.env` present (`GAME_DIR` set)
- Stack was down before this deploy
- Build and Test previously approved (PatchSecurity residual accepted)

## Actions

1. `docker compose up -d --build` — images built; **db failed**: port 3307 already allocated by `eternaljukebox-db-1`
2. Operator chose: stop conflicting container
3. `docker stop eternaljukebox-db-1`
4. `docker compose up -d` — success
5. Auth: Applied Auth + Character database migrations; Service Started; listening http://0.0.0.0:5000
6. World reached healthy; db healthy; web up
7. Auth retry (Q2): not required — first Auth start after db available succeeded

## Result

**Deployed** to this machine's Docker stack. Create-gear behaviour is live on Auth/World for client sessions.

## Upstream inputs referenced

- `cd-config`: `operation/deployment-pipeline/cd-config.md` (local Docker recreate via compose / start.bat -Update)
- `deployment-strategy`: `operation/deployment-pipeline/deployment-strategy.md` (recreate Auth/World; db volume retained)
- `build-test-results`: `construction/build-and-test/test-results.md` (scoped create-gear green; NFR1-SUITE Accept failure)
- `environment-inventory`: absent (environment-provisioning SKIP); inventory taken from workspace `docker-compose.yml` / `.env` and cd-config

# Deployment Execution Questions

Context: Pre-checks on this host (2026-12-04): Docker Engine available; `.env` present with `GAME_DIR` set and `PUBLIC_HOST` configured; compose project currently has **no** running containers (`docker compose ps` empty). Build and Test approved with accepted PatchSecurity residual. CD plan: recreate via `docker compose up -d --build` / `start.bat -Update`; Auth migrates Character DB on start.

## Q1. [release] Run the recreate now?

Should this stage execute the Docker recreate against this machine's stack now?

A. Yes — run `docker compose up -d --build` from the repo root on `feature/character-type-apply` and record the log
B. No — write the execution artifacts as a runbook only; I will run compose myself later
C. Stop — do not deploy; park until I say the window is open
X. Other (please specify)

[Answer]: A

## Q2. [release] Migration / Auth start gate

Auth applies Character EF migrations (including `startingOutfit`) on container start. How should a migrate/start failure be treated?

A. Fail the deployment: capture Auth logs, do not claim smoke passed, follow rollback-runbook if containers are bad
B. Continue and retry Auth once manually, then decide
X. Other (please specify)

[Answer]: B

## Q3. [release] Create-gear smoke (needs Landmark client)

Full product smoke needs a client create → zone-in → character select. What counts as smoke for this stage?

A. Automated only: containers healthy + Auth migrate succeeded + re-run scoped create-gear unit tests against the built code; client create smoke is manual checklist I run (or skip for now)
B. Block stage completion until I confirm client create smoke for Western/Fantasy/Sci-fi in chat or the answers file
C. Skip all smoke; health of compose services is enough
X. Other (please specify)

[Answer]: A

## Q4. [release] Players / downtime window

Compose recreate will briefly interrupt Auth/World if they were up (they are currently down). Proceed?

A. Window is open — recreate now is fine
B. Wait for my go-ahead after this question set (treat Q1 as runbook-only until I say go)
X. Other (please specify)

[Answer]: A

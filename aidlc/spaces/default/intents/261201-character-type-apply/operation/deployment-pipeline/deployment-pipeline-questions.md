# Deployment Pipeline Questions

Context: This bugfix ships StartingOutfit persist + CharCreateGear grant on Auth/World. CI Pipeline and Infrastructure Design were skipped (bugfix). Brownfield deploy evidence: `docker-compose.yml`, `start.ps1` / `start.bat -Update` (rebuild & up), MariaDB via compose `db`, existing `startingOutfit` migration under Database.Character. No AWS CD or multi-region topology is in-repo for this change.

## Q1. [release] Where this build is promoted

Where should this character-type-apply build be deployed?

A. This machine's Docker stack (`start.bat -Update` / `docker compose up -d --build`) — the usual LandmarkEmu path
B. Bare `dotnet` processes on this machine (no Docker rebuild)
C. A remote host that already runs the same compose layout (SSH/rsync then rebuild there)
X. Other (please specify)

[Answer]: A

## Q2. [release] How services are replaced

For Auth + World (and any dependent containers), which cutover fits this environment?

A. Recreate: rebuild images and recreate auth/world (and db stays) — stop old, start new (default for compose `--build`)
B. Rolling / dual-process cutover with both versions accepting players during switch
C. Blue/green with two full stacks and a traffic flip
X. Other (please specify)

[Answer]: A

## Q3. [release] Database / migration gate

The model now maps `character.startingOutfit` (migration already in tree). Before calling the deploy "done", what is required?

A. Ensure MariaDB has applied Character migrations (including `startingOutfit`) before restarting Auth/World; block smoke if migrate fails
B. Restart servers only; assume DB already has the column from an earlier run
C. Manual SQL review/apply outside the usual EF migrate path
X. Other (please specify)

[Answer]: A

## Q4. [release] Production / shared-player approval

Is an extra human gate required before players can use the new create-gear behaviour on the target stack?

A. No — owner of this stack may deploy after Build and Test approval (this bugfix)
B. Yes — named second approver before `compose up` / restart
C. Staging first, then a separate prod approval
X. Other (please specify)

[Answer]: A

## Q5. [release] Rollback when smoke fails

If post-deploy smoke fails (create → zone-in gear wrong, or Auth/World unhealthy), what is the rollback?

A. Redeploy previous known-good git revision (or prior images) with `compose up -d --build`, keep DB as-is (`startingOutfit` column is safe to leave)
B. Automated image tag flip to last-good without rebuilding from source
C. Restore DB snapshot as well as binaries
X. Other (please specify)

[Answer]: A

## Q6. [release] Feature flags

Does this bugfix need a feature flag to hide create-gear grant until toggled?

A. No — behaviour is on as soon as Auth/World with this build are running (code path is the flag)
B. Yes — gate grant behind a config/env flag (please say which)
X. Other (please specify)

[Answer]: A

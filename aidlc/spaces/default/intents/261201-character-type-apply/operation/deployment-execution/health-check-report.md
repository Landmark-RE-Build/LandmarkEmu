# Health Check Report — character-type-apply

## Compose status (post-deploy)

| Service | Status |
|---------|--------|
| db | Up (healthy), 127.0.0.1:3307->3306 |
| auth | Up (login UDP 20042, account TCP 5050->5000) |
| world | Up (healthy), UDP 19000 / TCP 19001 |
| web | Up, TCP 8080 |

## Migration gate

- Auth log: Applying Auth database migrations then Applying Character database migrations then Service Started
- Verdict: **Pass** (no migrate failure; Q2 retry unused)

## Notes

- `eternaljukebox-db-1` was stopped to free 3307; restart that project separately if needed later
- setup / icons one-shot containers completed as part of the bring-up path

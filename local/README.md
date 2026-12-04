# Local notes (`local/`)

Everything under this folder except this README is **gitignored**. Use it for
forward-looking, speculative, or half-baked material that should not ride along
in normal commits or get buried in tracked docs.

## Layout

| Path | Purpose |
|---|---|
| `local/bugs.md` | Session / chat bug list (survives branch switches; not in git) |
| `local/future/` | Future-looking details: revive ideas, ABI sketches, “maybe someday” design |
| `local/scratch/` | Throwaway dumps, one-off disassembly output, paste bins |

Create topic files as you go, e.g. `local/future/soemote-livedriver.md`.

Agents are instructed (`.cursor/rules/future-looking.mdc`) to write this class of
material here — never into `docs/`, `research/trace/`, or other tracked paths —
unless you explicitly ask to publish something into the repo.
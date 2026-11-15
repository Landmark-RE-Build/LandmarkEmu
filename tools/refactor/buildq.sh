#!/usr/bin/env bash
# buildq.sh: the single build / test queue of the rewrite. Every agent and every worktree builds and tests only
# through this script, so at most one `dotnet build` / test run uses the PC at a time (RAM and the C: disk filled up
# before when several ran at once).
#
# Usage (Git Bash on Windows, or bash on Linux; from any directory):
#   tools/refactor/buildq.sh build [--artifacts <dir>]
#       Release build of LandmarkEmulator.sln without PDBs, deterministic (-p:DebugType=none -p:Deterministic=true),
#       so two builds of the same source give byte-identical assemblies (the byte-compare of the verification
#       protocol). With --artifacts the output goes to <dir> (dotnet's --artifacts-path layout: <dir>/bin/<project>/
#       release/...), e.g. one folder per step; without it, to the projects' usual bin/Release folders.
#   tools/refactor/buildq.sh debug
#       Plain Debug build of the solution (what the tests use).
#   tools/refactor/buildq.sh test
#       Debug build of LandmarkEmulator.Tests, then the console test runner
#       (LandmarkEmulator.Tests/bin/Debug/net10.0/LandmarkEmulator.Tests.dll, run from its own folder). Prints the
#       runner's "Tests: N total, N passed, ..." line and every [FAIL] / [SKIP] line; exits non-zero on any failure
#       (a skip is shown, not failed: the verification protocol's "0 skipped" is checked by whoever reads it).
#   tools/refactor/buildq.sh all
#       debug, then test (one queue slot for both).
#   tools/refactor/buildq.sh tool <IlCompare|SplitPartial> [tool arguments...]
#       Release build of tools/refactor/<tool>/<tool>.csproj (not part of the solution), then runs it from the
#       repository root with the remaining arguments, e.g. `tool IlCompare --self-test` or `tool SplitPartial map.json
#       --dry-run`. The tool's output is shown in full and its exit code is passed through (IlCompare: 1 = differences).
#   tools/refactor/buildq.sh selftest
#       Checks the queue's own lock handling (take-over, release, races) on a scratch lock directory with dummy
#       owners. Takes no lock, runs no dotnet, touches nothing outside its scratch directory.
#
# The queue: a lock directory, created with mkdir (atomic on every file system). Whoever creates it owns the queue
# until it removes the directory; everyone else waits (polling every LMEMU_BUILDQ_POLL seconds, default 15) inside
# this script. The lock holds an `owner` file (a unique token, pid, Windows pid, worktree, start time) so a waiting run
# can tell who holds it, and so a run only ever deletes a lock that is provably its own:
#   * release: the lock is removed only when its owner file still carries this run's token (if someone took the
#     lock over meanwhile, it is theirs now and is left alone, with a warning). The token is made before the lock
#     directory and written into it at once; a run stopped between its mkdir and the end of that write leaves a lock
#     whose owner file is missing or has no token line yet, and its release removes that one too (nobody else can
#     own a lock that young: a take-over needs the stale age);
#   * take-over: a lock is stale when its owner pid is gone (or unreadable, e.g. a lock made by hand with just a name
#     in `owner`) AND it is older than LMEMU_BUILDQ_STALE seconds (default 7200 = 2 h). The stale directory is first
#     renamed aside (atomic, so two waiting runs can never both take it), then its owner is checked again: only if it
#     is still the stale owner that was judged (same token; same text for a token-less hand-made lock) is it deleted.
#     If a fresh lock had replaced it in between, it is moved back; if that is impossible (yet another run created
#     the lock meanwhile) it is left where it is, never deleted, and a loud warning names it.
#
# Fairness (Phase 4 core step 2): a waiting run takes a ticket, a file in <lock>.queue/ named by its arrival time (so
# the names sort in arrival order) and holding its pid like an owner file, and tries the lock only while no older
# ticket of a live run is there. A ticket whose run is gone (stopped while waiting) is removed by the next waiter that
# meets it; a run whose own ticket vanished takes a new one. The ticket only orders the waiters: the lock itself and
# its take-over rules are unchanged, so a run of an older copy of this script (no ticket) still queues safely, just
# without the order. The ticket is removed when the run takes the lock or stops.
#
# Every run, success or failure, ends with `dotnet build-server shutdown` (the compiler / MSBuild servers otherwise
# keep ~1 GB of RAM each) and then releases the lock (also on Ctrl+C / kill). A run stopped while still waiting does
# not shut the servers down: they belong to whoever holds the queue at that moment.
#
# A copy without .git (an export, e.g. the public export folder) is not next to the worktrees, so the default lock
# directory there is a private one that no other run shares: the script warns loudly when LMEMU_BUILDQ_LOCK is not
# set in that case (set it to the shared lock directory to queue with everyone else).
#
# Output: the full dotnet output goes to a log file; the terminal gets a short summary (errors, warning count, test
# summary, [FAIL] lines, the log path).
#
# Environment (all optional; no machine-specific paths are committed):
#   LMEMU_BUILDQ_LOCK   lock directory             (default: <parent of this repository>/.buildq-lock)
#   LMEMU_BUILDQ_LOGS   log directory              (default: <parent of this repository>/.buildq-logs)
#                       log file: <worktree folder name>-<YYYYmmdd-HHMMSS>.log
#   LMEMU_TMP           temp folder for dotnet     (exported as TEMP and TMP when set; keeps temp files off C:)
#   LMEMU_BUILDQ_POLL   seconds between lock polls (default 15)
#   LMEMU_BUILDQ_STALE  seconds before a dead owner's lock may be taken over (default 7200)
#   LMEMU_BUILDQ_NAME   a name written into the owner file (default: the worktree folder name)
#
# Exit codes: 0 ok, 1 build or test failure (tool: the tool's own exit code), 2 usage error.

set -u

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO="$(cd "$SCRIPT_DIR/../.." && pwd)"
PARENT="$(dirname "$REPO")"
WORKTREE="$(basename "$REPO")"

LOCK="${LMEMU_BUILDQ_LOCK:-$PARENT/.buildq-lock}"
LOGS="${LMEMU_BUILDQ_LOGS:-$PARENT/.buildq-logs}"
POLL="${LMEMU_BUILDQ_POLL:-15}"
STALE="${LMEMU_BUILDQ_STALE:-7200}"
NAME="${LMEMU_BUILDQ_NAME:-$WORKTREE}"
LOG=/dev/null          # set to the run's log file once it exists
ACQUIRE_TRIES=0        # 0 = wait forever; the self-test sets a limit
CMD=""

usage() {
    sed -n '2,/^# Exit codes/p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'
    exit 2
}

# A line for the terminal and the log.
say() {
    echo "$*"
    [ "$LOG" = /dev/null ] || echo "$*" >> "$LOG"
}

# ------------------------------------------------------------------------------------------------ the lock
# Everything here is a function, defined before anything runs, so `selftest` can drive the same code.

# A token nobody else can have: pid, nanoseconds (seconds where %N is not supported) and two random numbers.
new_token() {
    printf '%s-%s-%s%s\n' "$$" "$(date +%s%N 2>/dev/null || date +%s)" "$RANDOM" "$RANDOM"
}

# The token in an owner file ("" for none: missing file, or a hand-made lock without a token line).
owner_token() {
    sed -n 's/^token=//p' "$1" 2>/dev/null | head -n1
}

# Is the owner file <file> still the owner <text> that was judged? Same token when the judged text has one, else the
# same full text (a hand-made lock without a token).
same_owner() {
    local seen="$1" file="$2" seen_token
    seen_token="$(printf '%s\n' "$seen" | sed -n 's/^token=//p' | head -n1)"
    if [ -n "$seen_token" ]; then
        [ "$(owner_token "$file")" = "$seen_token" ]
    else
        [ "$(cat "$file" 2>/dev/null || true)" = "$seen" ]
    fi
}

# Liveness of the pid recorded in an owner file: the shell pid ($$, valid inside Git Bash / Linux) or, on Windows,
# the Windows pid (seen by ps -W). Unknown pid -> "not alive" (only the age rule then protects the lock).
owner_alive() {
    local owner="$1" pid winpid
    pid="$(sed -n 's/^pid=\([0-9][0-9]*\).*/\1/p' "$owner" 2>/dev/null | head -n1)"
    winpid="$(sed -n 's/^winpid=\([0-9][0-9]*\).*/\1/p' "$owner" 2>/dev/null | head -n1)"
    if [ -n "$pid" ] && kill -0 "$pid" 2>/dev/null; then return 0; fi
    if [ -n "$winpid" ] && ps -W >/dev/null 2>&1; then
        ps -W 2>/dev/null | awk -v p="$winpid" 'NR > 1 && $4 == p { found = 1 } END { exit !found }' && return 0
    fi
    return 1
}

lock_age() {
    local now mtime
    now="$(date +%s)"
    mtime="$(stat -c %Y "$LOCK" 2>/dev/null || echo "$now")"
    echo $(( now - mtime ))
}

lock_owner_text() {
    echo "$1" | sed -n 's/^name=//p;s/^worktree=//p' | tr '\n' ' '
}

# Test seam: the self-test redefines this to change the lock directory at the racy points of a take-over
# ("before_mv": after the stale check, before the rename; "after_mv": after the rename) and to look at the state
# right after acquire's mkdir ("after_mkdir"). A no-op otherwise.
buildq_hook() { :; }

# The waiting runs' tickets (see the header, "Fairness"): <lock>.queue/<arrival time, 20 digits>-<pid>-<random>.
queue_dir() { echo "$LOCK.queue"; }
TICKET=""       # this run's ticket while it waits ("" = none)

# Takes a ticket at the back of the queue. Without a queue folder (cannot be made) the run waits as before (no order).
take_ticket() {
    local stamp queue
    queue="$(queue_dir)"
    mkdir -p "$queue" 2>/dev/null || { TICKET=""; return 0; }
    stamp="$(date +%s%N 2>/dev/null)"
    case "$stamp" in ''|*[!0-9]*) stamp="$(date +%s)000000000" ;; esac
    TICKET="$queue/$(printf '%020d' "$stamp")-$$-$RANDOM"
    {
        echo "name=$NAME"
        echo "pid=$$"
        [ -r "/proc/$$/winpid" ] && echo "winpid=$(cat "/proc/$$/winpid")"
        echo "worktree=$REPO"
        echo "command=$CMD"
    } > "$TICKET.tmp" 2>/dev/null && mv -f "$TICKET.tmp" "$TICKET" 2>/dev/null || { rm -f "$TICKET.tmp"; TICKET=""; }
}

drop_ticket() {
    [ -n "$TICKET" ] && rm -f "$TICKET" "$TICKET.tmp"
    TICKET=""
}

# 0 when it is this run's turn: no ticket older than its own belongs to a live run (tickets of runs that are gone are
# removed on the way). A run without a ticket always has its turn (the old behaviour).
my_turn() {
    local t
    [ -n "$TICKET" ] || return 0
    [ -e "$TICKET" ] || take_ticket          # removed by someone who judged this run gone: back in the queue
    [ -n "$TICKET" ] || return 0
    for t in "$(queue_dir)"/*; do
        [ -e "$t" ] || continue
        case "$t" in *.tmp) continue ;; esac
        [ "$t" = "$TICKET" ] && return 0     # the names sort by arrival: every older ticket has been looked at
        if owner_alive "$t"; then return 1; fi
        rm -f "$t"                           # its run is gone
    done
    return 0
}

HAVE_LOCK=0     # 1 once the lock is ours and its owner file is complete
MADE_LOCK=0     # 1 from this run's mkdir on, while the owner file may still be incomplete
TOKEN=""

# Frees the queue, but only a lock that is still ours (see the header): its owner file carries our token, or, when
# this run was stopped between its mkdir and the end of the owner write, the owner file has no token yet.
release() {
    local token
    if [ "$HAVE_LOCK" = 1 ] || [ "$MADE_LOCK" = 1 ]; then
        token="$(owner_token "$LOCK/owner")"
        if [ -d "$LOCK" ] && { [ "$token" = "$TOKEN" ] || { [ "$HAVE_LOCK" = 0 ] && [ -z "$token" ]; }; }; then
            rm -rf "$LOCK"
        else
            say "buildq: WARNING: the lock $LOCK is no longer this run's (owner now: $(lock_owner_text "$(cat "$LOCK/owner" 2>/dev/null || true)")); left it alone" >&2
        fi
        HAVE_LOCK=0
        MADE_LOCK=0
    fi
}

# Takes over a stale lock whose owner file read <seen>. Always returns 0 (the caller loops back to mkdir).
take_over() {
    local seen="$1" moved="$LOCK.stale.$$.$RANDOM"
    # Re-read just before the rename: if the owner changed meanwhile, someone else already took over.
    same_owner "$seen" "$LOCK/owner" || return 0
    buildq_hook before_mv
    # -T: never move the lock INTO an existing directory of that name.
    mv -T "$LOCK" "$moved" 2>/dev/null || return 0   # gone, or renamed by another waiter: try again
    buildq_hook after_mv
    if same_owner "$seen" "$moved/owner"; then
        say "buildq: took over a stale lock ($(lock_owner_text "$seen"))"
        rm -rf "$moved"
        return 0
    fi
    # What we moved is not the stale lock that was judged: a fresh lock replaced it between the check and the rename.
    # Put it back untouched. If the name is taken again (yet another run made a lock meanwhile), leave it aside: a
    # live lock this run did not create is never deleted.
    if [ ! -e "$LOCK" ] && mv -T "$moved" "$LOCK" 2>/dev/null; then
        say "buildq: a fresh lock replaced the stale one during the take-over; put it back untouched"
    else
        say "buildq: WARNING: a live lock was renamed to $moved during a stale take-over and could not be put back" \
            "($LOCK exists again). It was NOT deleted; its owner: $(lock_owner_text "$(cat "$moved/owner" 2>/dev/null || true)")." \
            "Two runs may now overlap; remove $moved by hand once its owner has finished." >&2
    fi
    return 0
}

# Waits for the queue and takes it. Returns 1 only when ACQUIRE_TRIES (self-test) runs out.
acquire() {
    local announced=0 owner_text tries=0
    mkdir -p "$(dirname "$LOCK")"
    take_ticket
    while :; do
        # The token first, so the owner file can be written the moment the lock exists; HAVE_LOCK only once it is
        # complete (a run stopped in between leaves a lock its release still removes: MADE_LOCK, see release).
        TOKEN="$(new_token)"
        if my_turn && mkdir "$LOCK" 2>/dev/null; then
            drop_ticket
            MADE_LOCK=1
            buildq_hook after_mkdir
            {
                echo "name=$NAME"
                echo "token=$TOKEN"
                echo "pid=$$"
                [ -r "/proc/$$/winpid" ] && echo "winpid=$(cat "/proc/$$/winpid")"
                echo "worktree=$REPO"
                echo "command=$CMD"
                echo "time=$(date +%s) ($(date '+%Y-%m-%d %H:%M:%S %z'))"
            } > "$LOCK/owner"
            HAVE_LOCK=1
            return 0
        fi
        # Held by someone (or an older waiter's turn). Stale? (owner gone AND older than the limit)
        owner_text="$(cat "$LOCK/owner" 2>/dev/null || true)"
        if [ -d "$LOCK" ] && ! owner_alive "$LOCK/owner" && [ "$(lock_age)" -ge "$STALE" ]; then
            take_over "$owner_text"
            continue
        fi
        tries=$((tries + 1))
        if [ "$ACQUIRE_TRIES" -gt 0 ] && [ "$tries" -ge "$ACQUIRE_TRIES" ]; then
            return 1
        fi
        if [ "$announced" = 0 ]; then
            say "buildq: waiting for the build queue ($LOCK), held by: $(echo "$owner_text" | tr '\n' ' ')${TICKET:+ (in line: $(ls "$(queue_dir)" 2>/dev/null | grep -vc '\.tmp$') waiting)}"
            announced=1
        fi
        sleep "$POLL"
    done
}

# The warning for a copy without .git whose lock would be private (empty output = nothing to warn about).
# Arguments: <repository folder> <value of LMEMU_BUILDQ_LOCK ("" = unset)> <lock directory in use>.
private_lock_warning() {
    local repo="$1" lockvar="$2" lock="$3"
    if [ ! -e "$repo/.git" ] && [ -z "$lockvar" ]; then
        echo "buildq: WARNING: $repo has no .git (an export or a copy?), and LMEMU_BUILDQ_LOCK is not set."
        echo "buildq: WARNING: the queue lock is therefore $lock, which the worktrees do not share:"
        echo "buildq: WARNING: this run is NOT queued with the other builds. Set LMEMU_BUILDQ_LOCK to the shared lock."
    fi
}

# ------------------------------------------------------------------------------------------------ selftest
# Simulates the edge cases on a scratch lock directory: dummy owner files, ages set with touch, and buildq_hook to
# change the lock directory exactly at the racy points of a take-over.
selftest() {
    local scratch pass=0 fail=0 dead=999999 other msg
    scratch="${LMEMU_TMP:-${TMPDIR:-/tmp}}/buildq-selftest.$$.$RANDOM"
    mkdir -p "$scratch" || { echo "selftest: cannot create $scratch" >&2; return 1; }
    while kill -0 "$dead" 2>/dev/null; do dead=$((dead + 1)); done   # a pid that is not running
    LOCK="$scratch/lock"; LOG="$scratch/log"; POLL=0; STALE=7200; ACQUIRE_TRIES=2; CMD=selftest; NAME=selftest
    : > "$LOG"
    check() { if eval "$2"; then pass=$((pass + 1)); echo "  PASS  $1"; else fail=$((fail + 1)); echo "  FAIL  $1"; fi; }
    # a lock made by "someone else": owner file with the given token and pid, optionally aged
    fake_lock() {   # <dir> <token> <pid> [age-in-hours]
        mkdir -p "$1"
        printf 'name=other\ntoken=%s\npid=%s\nworktree=elsewhere\n' "$2" "$3" > "$1/owner"
        if [ -n "${4:-}" ]; then touch -d "$4 hours ago" "$1/owner" "$1"; fi
    }
    reset() { rm -rf "$scratch"/lock*; HAVE_LOCK=0; MADE_LOCK=0; TOKEN=""; TICKET=""; buildq_hook() { :; }; }
    # a waiting run's ticket: <age-in-seconds> (older = smaller name) and pid
    fake_ticket() {   # <seconds ago> <pid>
        local queue stamp
        queue="$(queue_dir)"; mkdir -p "$queue"
        stamp=$(( ($(date +%s) - $1) * 1000000000 ))
        printf 'name=other\npid=%s\nworktree=elsewhere\n' "$2" > "$queue/$(printf '%020d' "$stamp")-$2-1"
    }

    echo "buildq self-test (scratch: $scratch)"

    # 1. free queue: acquire writes our token, release removes the lock
    reset
    acquire; check "acquire on a free queue" '[ "$HAVE_LOCK" = 1 ] && [ -n "$TOKEN" ] && [ "$(owner_token "$LOCK/owner")" = "$TOKEN" ]'
    release; check "release removes our own lock" '[ ! -e "$LOCK" ]'

    # 2. release must not remove a lock that is no longer ours
    reset
    acquire
    rm -rf "$LOCK"; fake_lock "$LOCK" other-token-2 $$
    release 2>/dev/null
    check "release leaves a lock that someone else owns now" '[ "$(owner_token "$LOCK/owner")" = other-token-2 ]'

    # 3. a stale lock (dead pid, 3 hours old) is taken over
    reset
    fake_lock "$LOCK" stale-token-3 "$dead" 3
    acquire
    check "stale lock (dead owner, older than the limit) is taken over" '[ "$HAVE_LOCK" = 1 ] && [ "$(owner_token "$LOCK/owner")" = "$TOKEN" ]'
    check "the stale directory is gone after the take-over" '[ -z "$(ls -d "$LOCK".stale.* 2>/dev/null)" ]'
    release

    # 4. a hand-made lock without token or pid, old: taken over too
    reset
    mkdir -p "$LOCK"; echo "name=by-hand" > "$LOCK/owner"; touch -d "3 hours ago" "$LOCK/owner" "$LOCK"
    acquire
    check "old hand-made lock without a token is taken over" '[ "$HAVE_LOCK" = 1 ] && [ "$(owner_token "$LOCK/owner")" = "$TOKEN" ]'
    release

    # 5. dead owner but young lock: not taken (waits, here: gives up after ACQUIRE_TRIES)
    reset
    fake_lock "$LOCK" young-token-5 "$dead"
    acquire >/dev/null; other=$?
    check "young lock of a dead owner is not taken over" '[ "$other" = 1 ] && [ "$HAVE_LOCK" = 0 ] && [ "$(owner_token "$LOCK/owner")" = young-token-5 ]'

    # 6. live owner, old lock: not taken
    reset
    fake_lock "$LOCK" live-token-6 $$ 3
    acquire >/dev/null; other=$?
    check "old lock of a live owner is not taken over" '[ "$other" = 1 ] && [ "$(owner_token "$LOCK/owner")" = live-token-6 ]'

    # 7. race: between the stale check and the rename, the stale lock is replaced by a fresh live one
    reset
    fake_lock "$LOCK" stale-token-7 "$dead" 3
    buildq_hook() { if [ "$1" = before_mv ]; then rm -rf "$LOCK"; fake_lock "$LOCK" fresh-token-7 $$; buildq_hook() { :; }; fi; }
    acquire >/dev/null; other=$?
    check "a fresh lock that replaced the stale one is put back untouched" \
        '[ "$other" = 1 ] && [ "$HAVE_LOCK" = 0 ] && [ "$(owner_token "$LOCK/owner")" = fresh-token-7 ] && [ -z "$(ls -d "$LOCK".stale.* 2>/dev/null)" ]'

    # 8. race: as 7, and yet another lock appears right after the rename, so the fresh one cannot be put back
    reset
    fake_lock "$LOCK" stale-token-8 "$dead" 3
    buildq_hook() {
        case "$1" in
            before_mv) rm -rf "$LOCK"; fake_lock "$LOCK" fresh-token-8 $$ ;;
            after_mv) fake_lock "$LOCK" third-token-8 $$; buildq_hook() { :; } ;;
        esac
    }
    msg="$(acquire 2>&1)"
    other="$(ls -d "$LOCK".stale.* 2>/dev/null | head -n1)"
    check "a live lock that cannot be put back is left aside, never deleted" \
        '[ -n "$other" ] && [ "$(owner_token "$other/owner")" = fresh-token-8 ] && [ "$(owner_token "$LOCK/owner")" = third-token-8 ]'
    check "... and the run warns about it" 'echo "$msg" | grep -q "WARNING: a live lock was renamed"'

    # 9. the owner changed between reading it and the take-over: nothing is moved
    reset
    fake_lock "$LOCK" stale-token-9 "$dead" 3
    take_over "$(printf 'name=other\ntoken=some-older-token\n')"
    check "take-over of an owner that changed meanwhile moves nothing" '[ "$(owner_token "$LOCK/owner")" = stale-token-9 ] && [ -z "$(ls -d "$LOCK".stale.* 2>/dev/null)" ]'

    # 10a. right after the mkdir the token is already known and the lock is not yet claimed as complete
    reset
    buildq_hook() { if [ "$1" = after_mkdir ]; then other="$HAVE_LOCK:$MADE_LOCK:${TOKEN:+token}"; fi; }
    other=""; acquire
    check "the token exists before the owner write, HAVE_LOCK only after it" \
        '[ "$other" = "0:1:token" ] && [ "$HAVE_LOCK" = 1 ] && [ "$(owner_token "$LOCK/owner")" = "$TOKEN" ]'
    release

    # 10b. a run stopped between its mkdir and the owner write: its release removes the lock (no owner file yet)
    reset
    TOKEN="$(new_token)"; mkdir -p "$LOCK"; MADE_LOCK=1
    release
    check "release removes this run's lock whose owner file was never written" '[ ! -e "$LOCK" ] && [ "$MADE_LOCK" = 0 ]'

    # 10c. ... or stopped half way through the owner write (a name line, no token yet)
    reset
    TOKEN="$(new_token)"; mkdir -p "$LOCK"; echo "name=selftest" > "$LOCK/owner"; MADE_LOCK=1
    release
    check "release removes this run's lock whose owner file has no token yet" '[ ! -e "$LOCK" ]'

    # 10d. ... but never a lock whose owner file carries someone else's token
    reset
    TOKEN="$(new_token)"; fake_lock "$LOCK" other-token-10d $$; MADE_LOCK=1
    release 2>/dev/null
    check "a half-made lock that now carries another token is left alone" '[ "$(owner_token "$LOCK/owner")" = other-token-10d ]'

    # 12. fairness: the tickets of the waiting runs
    reset
    fake_ticket 60 $$
    acquire >/dev/null; other=$?
    check "a free queue is not taken while an older live run waits" '[ "$other" = 1 ] && [ "$HAVE_LOCK" = 0 ] && [ ! -e "$LOCK" ]'
    check "... and its ticket stays in line behind it" '[ -n "$TICKET" ] && [ -e "$TICKET" ]'
    drop_ticket
    reset
    fake_ticket 60 "$dead"
    acquire
    check "the ticket of a run that is gone is removed and the queue taken" '[ "$HAVE_LOCK" = 1 ] && [ -z "$(ls "$(queue_dir)")" ]'
    check "the run's own ticket is gone once it holds the lock" '[ -z "$TICKET" ]'
    release
    reset
    acquire; other="$TICKET"; release
    TICKET=""; take_ticket; fake_ticket -60 $$
    check "a younger waiter does not block an older one" 'my_turn'
    rm -f "$TICKET"
    check "a run whose ticket vanished takes a new one" 'my_turn && [ -e "$TICKET" ]'
    drop_ticket

    # 11. the export warning
    mkdir -p "$scratch/export" "$scratch/worktree"; echo "gitdir: elsewhere" > "$scratch/worktree/.git"
    check "copy without .git and no LMEMU_BUILDQ_LOCK: warns" '[ -n "$(private_lock_warning "$scratch/export" "" "$scratch/x")" ]'
    check "copy without .git but LMEMU_BUILDQ_LOCK set: no warning" '[ -z "$(private_lock_warning "$scratch/export" "$scratch/shared" "$scratch/shared")" ]'
    check "worktree (.git file): no warning" '[ -z "$(private_lock_warning "$scratch/worktree" "" "$scratch/x")" ]'

    rm -rf "$scratch"
    echo "buildq self-test: $pass passed, $fail failed"
    [ "$fail" = 0 ]
}

# ------------------------------------------------------------------------------------------------ arguments
CMD="${1:-}"
[ -n "$CMD" ] || usage
shift
ARTIFACTS=""
TOOL=""
TOOL_ARGS=()
case "$CMD" in
    build|debug|test|all|selftest)
        while [ $# -gt 0 ]; do
            case "$1" in
                --artifacts)
                    [ $# -ge 2 ] || { echo "buildq: --artifacts needs a directory" >&2; exit 2; }
                    ARTIFACTS="$2"; shift 2 ;;
                -h|--help) usage ;;
                *) echo "buildq: unknown argument '$1'" >&2; exit 2 ;;
            esac
        done ;;
    tool)
        TOOL="${1:-}"
        case "$TOOL" in
            IlCompare|SplitPartial) shift; TOOL_ARGS=("$@") ;;
            *) echo "buildq: tool needs IlCompare or SplitPartial, got '$TOOL'" >&2; exit 2 ;;
        esac ;;
    -h|--help|help) usage ;;
    *) echo "buildq: unknown command '$CMD' (build | debug | test | all | tool | selftest)" >&2; exit 2 ;;
esac
if [ -n "$ARTIFACTS" ] && [ "$CMD" != "build" ]; then
    echo "buildq: --artifacts only applies to 'build'" >&2; exit 2
fi
if [ "$CMD" = selftest ]; then
    selftest
    exit $?
fi

WARNING="$(private_lock_warning "$REPO" "${LMEMU_BUILDQ_LOCK:-}" "$LOCK")"
[ -z "$WARNING" ] || echo "$WARNING" >&2

# Windows paths for dotnet when running under Git Bash (cygpath exists there); plain paths elsewhere.
winpath() {
    if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else printf '%s\n' "$1"; fi
}

if [ -n "${LMEMU_TMP:-}" ]; then
    mkdir -p "$LMEMU_TMP" 2>/dev/null || true
    TEMP="$(winpath "$LMEMU_TMP")"; TMP="$TEMP"
    export TEMP TMP
fi
# No first-run banner / telemetry prompts in logs; the classic console logger (the terminal logger rewrites lines).
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 MSBUILDTERMINALLOGGER=off

mkdir -p "$LOGS"
STAMP="$(date +%Y%m%d-%H%M%S)"
LOG="$LOGS/$WORKTREE-$STAMP.log"
echo "buildq $CMD${ARTIFACTS:+ --artifacts $ARTIFACTS}${TOOL:+ $TOOL ${TOOL_ARGS[*]}} in $REPO, started $(date '+%Y-%m-%d %H:%M:%S %z')" > "$LOG"
[ -z "$WARNING" ] || echo "$WARNING" >> "$LOG"

finish() {
    local code=$?
    # Always stop the compiler servers, then free the queue for the next agent.
    if command -v dotnet >/dev/null 2>&1 && [ "$HAVE_LOCK" = 1 ]; then
        echo "== dotnet build-server shutdown" >> "$LOG"
        dotnet build-server shutdown >> "$LOG" 2>&1 || true
    fi
    release
    drop_ticket
    exit "$code"
}
trap finish EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

# ------------------------------------------------------------------------------------------------ steps
# compiled_note <stamp> <find root> <path pattern>: " (incremental: N of M projects compiled ...)" when some of the
# intermediate assemblies under <root> matching <pattern> (obj/<configuration>/..., one per project) are not newer than
# <stamp>: MSBuild skips the compiler for an up-to-date project, so that project's warnings are not in the count
# (Phase 4 core step 3). Empty when every one was compiled, or none is found.
compiled_note() {
    local stamp="$1" root="$2" pattern="$3" total=0 newer=0 f
    while IFS= read -r f; do
        total=$((total + 1))
        [ "$f" -nt "$stamp" ] && newer=$((newer + 1))
    done < <(find "$root" -mindepth 3 -maxdepth 5 -path "$pattern" -name '*.dll' ! -path '*/ref/*' ! -path '*/refint/*' \
        ! -path '*/tools/*' 2>/dev/null)
    if [ "$total" -gt 0 ] && [ "$newer" -lt "$total" ]; then
        printf ' (incremental: %s of %s projects compiled, so the others'"'"' warnings are not counted; a full count needs a build into a new --artifacts folder)' \
            "$newer" "$total"
    fi
}

# run_build <label> <dotnet build args...>: builds, appends the output to the log, prints the summary. BUILD_OBJ (a
# find root and an obj path pattern) says where the build's intermediate assemblies are, for compiled_note.
run_build() {
    local label="$1"; shift
    local out start rc errors warnings stamp note=""
    out="$LOG.step"   # next to the log, not in /tmp (Git Bash maps /tmp to C:)
    stamp="$LOG.stamp"
    start="$(date +%s)"
    touch -d "@$((start - 1))" "$stamp" 2>/dev/null || touch "$stamp"
    echo "== $label: dotnet $*" >> "$LOG"
    (cd "$REPO" && dotnet "$@") > "$out" 2>&1
    rc=$?
    cat "$out" >> "$LOG"
    # MSBuild prints every diagnostic twice (inline and in the closing summary); count distinct lines.
    errors="$(grep -E ': error [A-Z]+[0-9]*:|: error :' "$out" | sed 's/^ *//' | sort -u)"
    warnings="$(grep -E ': warning [A-Z]+[0-9]*:' "$out" | sed 's/^ *//' | sort -u | grep -c . || true)"
    if [ -n "${BUILD_OBJ_ROOT:-}" ]; then
        note="$(compiled_note "$stamp" "$BUILD_OBJ_ROOT" "$BUILD_OBJ_PATTERN")"
    fi
    rm -f "$stamp"
    printf '%-6s %s in %ss, %s warning(s)%s, %s error(s)\n' "$label" "$([ $rc -eq 0 ] && echo ok || echo FAILED)" \
        "$(( $(date +%s) - start ))" "${warnings:-0}" "$note" "$(printf '%s' "$errors" | grep -c . || true)"
    if [ -n "$errors" ]; then
        printf '%s\n' "$errors" | head -n 30
    elif [ $rc -ne 0 ]; then
        tail -n 15 "$out"
    fi
    rm -f "$out"
    return $rc
}

step_build() {
    local args=(build LandmarkEmulator.sln -c Release -p:DebugType=none -p:Deterministic=true -nologo -tl:off)
    if [ -n "$ARTIFACTS" ]; then
        mkdir -p "$ARTIFACTS"
        args+=(--artifacts-path "$(winpath "$(cd "$ARTIFACTS" && pwd)")")
        BUILD_OBJ_ROOT="$(cd "$ARTIFACTS" && pwd)/obj" BUILD_OBJ_PATTERN='*/release/*' run_build release "${args[@]}"
    else
        BUILD_OBJ_ROOT="$REPO" BUILD_OBJ_PATTERN='*/obj/Release/*' run_build release "${args[@]}"
    fi
}

step_debug() {
    BUILD_OBJ_ROOT="$REPO" BUILD_OBJ_PATTERN='*/obj/Debug/*' run_build debug build LandmarkEmulator.sln -nologo -tl:off
}

step_test() {
    BUILD_OBJ_ROOT="$REPO" BUILD_OBJ_PATTERN='*/obj/Debug/*' \
        run_build tests build LandmarkEmulator.Tests/LandmarkEmulator.Tests.csproj -nologo -tl:off || return 1
    local dir="$REPO/LandmarkEmulator.Tests/bin/Debug/net10.0" out rc summary
    out="$LOG.step"
    echo "== test: dotnet LandmarkEmulator.Tests.dll (in $dir)" >> "$LOG"
    (cd "$dir" && dotnet LandmarkEmulator.Tests.dll) > "$out" 2>&1
    rc=$?
    cat "$out" >> "$LOG"
    summary="$(grep -E '^Tests: ' "$out" | tail -n 1)"
    grep -E '^\[(FAIL|SKIP)\]' "$out" | head -n 50
    if [ -n "$summary" ]; then
        echo "$summary"
    else
        echo "test: no 'Tests:' summary line (runner exit $rc); last lines:"
        tail -n 15 "$out"
        rc=1
    fi
    # A failure in the summary fails the step even if the runner's exit code said otherwise.
    if ! echo "$summary" | grep -qE ' 0 failed'; then rc=1; fi
    rm -f "$out"
    return $rc
}

# tool <name> [args...]: Release build of the tool project, then run it from the repository root. Returns the tool's
# exit code (2 when the build fails, so a build failure is never read as "IlCompare found differences").
step_tool() {
    local project="tools/refactor/$TOOL/$TOOL.csproj" dll="$REPO/tools/refactor/$TOOL/bin/Release/net10.0/$TOOL.dll" rc
    run_build "$TOOL" build "$project" -c Release -nologo -tl:off || return 2
    echo "== tool: dotnet $TOOL.dll ${TOOL_ARGS[*]}" >> "$LOG"
    (cd "$REPO" && dotnet "$dll" "${TOOL_ARGS[@]}") 2>&1 | tee -a "$LOG"
    rc=${PIPESTATUS[0]}
    return "$rc"
}

# ------------------------------------------------------------------------------------------------ main
acquire
echo "buildq: $CMD in $REPO (log: $LOG)"
RC=0
case "$CMD" in
    build) step_build || RC=1 ;;
    debug) step_debug || RC=1 ;;
    test)  step_test  || RC=1 ;;
    all)   step_debug && step_test || RC=1 ;;
    tool)  step_tool; RC=$? ;;
esac
echo "buildq: $CMD $([ $RC -eq 0 ] && echo passed || echo "FAILED (exit $RC)") (full log: $LOG)"
exit $RC

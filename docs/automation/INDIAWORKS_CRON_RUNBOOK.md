# IndiaWorks Hermes Cron Runbook

One invocation -> one Story ID -> verification -> result -> stop.

The installed one-story cron job must be native agent-backed, matching the
AgenticSEO visible-session pattern:

- `script`: empty / `null`
- `no_agent`: `false`
- `deliver`: `local,bot-chat`
- `failure_deliver`: `local,bot-chat`
- `workdir`: `C:\Projects\IndiaWorks`

This shape creates a normal Hermes run-history session for each coding run. The
agent itself must run the repository-local commands listed in the cron prompt:
`cron/validate_working_set.py`, `cron/prepare_run.py`,
`cron/story_runtime.py`, and `cron/finalize_run.py`. The older
`indiaworks_story.py` no-agent wrapper is retained only as a recovery tool for
manual/local execution; it must not be the scheduled one-story job when visible
run-history sessions are required.

The coding model belongs to the Hermes cron job, not the repository script.
Keep provider/model unset by default so the job follows the normal Hermes model
selection and remains editable from the cron edit modal. To pin a temporary
model during an incident, use:

```powershell
hermes cron edit 2f464807b97a --provider <provider> --model <model> --reasoning-effort high
```

Do not pin the cron to time-limited promotional free models. The old
`upstage/solar-pro4:free` route on Nous and the
`nvidia/nemotron-3-super-120b-a12b` route have both produced credit or
availability failures in Hermes runs. As of 2026-10-07, the active IndiaWorks
one-story job intentionally has no pinned provider/model and uses
`reasoning_effort=high`, so the model can be changed from the Hermes cron edit
modal without repository edits.

Before scheduling:

```powershell
python cron/validate_working_set.py --root .
dotnet build IndiaWorks.slnx -c Release
dotnet test IndiaWorks.slnx -c Release --no-build
```

The oldest incomplete sprint remains visible for monitoring. The executable
sprint is the earliest sprint containing the sole `IN PROGRESS` story or a
dependency-ready `TODO`. Do not bypass earlier `TODO`/`IN PROGRESS` work, but a
sprint containing only `DONE` and explicitly `BLOCKED` stories may roll over.
Blocked holdovers stay canonical and must be reported until resolved.

The watchdog entrypoint is `cron/cron_continue_watchdog.py`. It is intended to
retry only the same `IN PROGRESS` story and must not start fresh `TODO` work.
It follows the Scapier continue-watchdog pattern: one OS-held tick lock,
same-story retries, persisted retry/backoff, process identity checks before
recovery, and truthful finalization through the existing proof/outbox/finalizer
path. It must respect pauses, blockers, unmet dependencies, sprint gates, and
the original scheduler window.

The watchdog must classify common waste patterns before spending another model
turn:

- Nested duplicate source trees under `src/web/src/web` or
  `src/web/src/web.backup`.
- Repeated failed checks with no selected-story delivery files changed.
- Runs that exit without useful `REPORT.json` summary, blocker, or AC evidence.
- Progress that touches only automation, `.hermes`, generated docs, Angular
  cache/dist, `bin`, `obj`, or editor files when the story is not about those
  surfaces.

Those conditions should produce health flags, retry backoff, or human review;
they are not evidence of successful implementation.

Reference BRD, FRD, DFD, architecture, spreadsheet and diagram artifacts are
source material. Do not delete them as generated duplicates.

Agent package acceptance checklist items under section 15 are exposed to Hermes
as `AC1`, `AC2`, and so on when explicit `**ACn:**` labels are not present. Use
those IDs in `story_runtime.py check` and `story_runtime.py report` evidence so
each small agent has a deterministic way to prove completion.

For Angular stories, the canonical root is `src/web`; imports must not include
the `.ts` extension, and component template/style paths must resolve beside the
component. For backend stories, preserve the .NET modular monolith with
HotChocolate GraphQL as the primary product API, limited REST infrastructure
edges, and SQL Server/EF Core code-first migrations as the schema authority.

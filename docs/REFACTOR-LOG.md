# Refactoring Playbook: Legacy ASP.NET → Modern .NET 8

This is the playbook I'd follow on a real legacy modernization project.
The goal is **incremental** — never a big-bang rewrite. Each step is
shippable on its own.

## Phase 0 — Stabilize (don't migrate yet)

Before anything else, get the legacy app to a state where you can refactor
safely.

- [ ] Get a **CI build** passing (even just compilation)
- [ ] Add **smoke tests** against critical endpoints (just hit them, assert 200)
- [ ] Set up **structured logging** in legacy (add Serilog to .NET Framework)
- [ ] Document **external dependencies** (DBs, queues, third-party APIs)
- [ ] Identify the **top 5 endpoints by traffic** — these get migrated first

## Phase 1 — Bridge to .NET Standard 2.0

Goal: shared business logic between legacy and new code.

- [ ] Create a `Domain` library targeting `netstandard2.0`
- [ ] Move **pure business logic** out of legacy services into Domain
- [ ] Legacy app references Domain via project reference
- [ ] Add **unit tests** for the now-isolated Domain logic

## Phase 2 — Introduce DI in legacy

Goal: make services testable without changing their behavior.

- [ ] Add `Microsoft.Extensions.DependencyInjection` to legacy app
- [ ] **Extract interfaces** from static services (e.g. `IEmailService`, `IClock`)
- [ ] Resolve interfaces from container in controllers (use `HttpControllerActivator`)
- [ ] **Static methods now adapter-only** — implementations live in DI

## Phase 3 — Add async paths bottom-up

Goal: stop blocking ASP.NET threads.

- [ ] Add **async overloads** to repositories alongside sync versions
- [ ] Update services to use async overloads
- [ ] Update controllers to be `async Task<IHttpActionResult>`
- [ ] **Keep sync overloads** until nothing calls them — then delete

## Phase 4 — Strangler Fig: stand up new ASP.NET Core app

Goal: route some traffic to new code without breaking anything.

- [ ] Create new `WebApi` project on .NET 8
- [ ] Reference shared Domain library
- [ ] Pick **one read-only endpoint** to migrate first (lowest risk)
- [ ] Set up **reverse proxy** (YARP / nginx) to route that endpoint to new app
- [ ] Monitor side-by-side for a week — same logs, same metrics
- [ ] If stable: migrate the next endpoint

## Phase 5 — Replace data access

Goal: move off ADO.NET to EF Core / Dapper.

- [ ] **Don't migrate everything at once** — go endpoint by endpoint
- [ ] For each new endpoint, write **EF Core entities** matching the schema
- [ ] **Don't change the schema yet** — that's a separate project
- [ ] Add **integration tests** with Testcontainers against real Postgres/SQL Server

## Phase 6 — Decommission legacy

Goal: turn off the old app.

- [ ] After all endpoints are migrated, set legacy app to **read-only mode**
- [ ] Wait 1-2 weeks watching for forgotten dependencies (cron jobs, internal calls)
- [ ] Take legacy app offline
- [ ] Archive the source code (don't delete — useful for audits)

## Anti-patterns to avoid

❌ **Big-bang rewrite** — kills 80% of modernization projects
❌ **Adding features during migration** — scope creep destroys timelines
❌ **Migrating without tests** — you can't refactor what you can't verify
❌ **Pure rewrite without strangler fig** — too much risk before any value

## Realistic timeline

For a typical 50-endpoint, 100K-LOC ASP.NET Web API:

| Phase | Duration |
|---|---|
| Phase 0 | 2-3 weeks |
| Phase 1 | 3-4 weeks |
| Phase 2 | 4-6 weeks |
| Phase 3 | 2-3 months |
| Phase 4 | starts after Phase 1, runs ~6 months |
| Phase 5 | parallel with Phase 4 |
| Phase 6 | 2 weeks |

**Total: 9-12 months** for a thoughtful migration that doesn't break business.
Rushing to 6 months means cutting tests or skipping incremental rollout —
both lead to 3 AM phone calls.

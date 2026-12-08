# MiniTube

A small YouTube-style app built to **learn microservices** (.NET) and **TypeScript** (React). Learning comes first: prefer clear, conventional code over clever code, and when a step introduces a new concept (outbox, JWKS, SAS URLs, idempotency…), explain it in two or three sentences.

- `docs/ARCHITECTURE.md`: services, API, message contracts, storage layout, decisions. **This is the source of truth.** If a change alters an endpoint, a message or a boundary, update this file in the same change.
- `docs/PLAN.md`: phases in order. Work on one phase at a time, tick its boxes when done, and stop at the end of a phase so the owner can run the **Done when** check and the **Learn** experiment.

## Stack
.NET 10 (LTS) Minimal APIs · YARP · Wolverine + RabbitMQ · PostgreSQL + EF Core · Azurite (Azure.Storage.Blobs) · ffmpeg · xUnit + Testcontainers · React + TypeScript (Vite, strict) · TanStack Query · React Router · Docker Compose · OpenTelemetry → standalone Aspire dashboard

## Rules
- A service only touches **its own database**. No shared DbContext, no cross-database queries.
- **No service-to-service HTTP calls while handling a request.** Cross-service work goes through RabbitMQ. (Fetching Identity's JWKS at startup is the one exception.)
- `src/Contracts` holds message records only: no logic, no references to other projects.
- Message handlers must be idempotent.
- Don't use MassTransit (v9 is commercial) or MinIO (no community images). Don't use MediatR or AutoMapper; plain code is enough here.
- TypeScript: `strict: true`, no `any`. API types live in `frontend/src/api/types.ts`.
- Every service calls `AddServiceDefaults()` (telemetry + `/health`).

## Commands
- `docker compose up --build`: everything. App at http://localhost:8080, dashboard http://localhost:18888, RabbitMQ http://localhost:15672
- `docker compose up postgres rabbitmq azurite dashboard`: only the infrastructure, to run a service from the IDE
- `dotnet test`: needs Docker running (Testcontainers). Uses Microsoft.Testing.Platform (opted in via `global.json`)
- `dotnet ef migrations add <Name> --project src/<Service>`: `dotnet-ef` is a local tool (`dotnet tool restore` once)
- `dotnet run scripts/list-blobs.cs`: list the containers and blobs in the local Azurite
- `cd frontend && npm run dev`: frontend with hot reload

## Agent skills

### Issue tracker

GitHub Issues, through the `gh` CLI. See `docs/agents/issue-tracker.md`.

### Triage labels

Default five labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

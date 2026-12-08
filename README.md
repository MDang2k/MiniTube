# MiniTube

A small YouTube-style video platform for learning the microservices pattern with .NET and React + TypeScript.

Upload a video, and it is stored, transcoded to 480p with a thumbnail by a background worker, and then playable in the browser. Behind that are three services that each own their data and talk through RabbitMQ.

```
browser ──► Gateway (YARP) ──► Identity ──► identity_db
   │                      └──► Catalog  ──► catalog_db
   │                               │ ▲
   │                       command │ │ events      (RabbitMQ, Wolverine)
   │                               ▼ │
   └── upload directly ──► Azurite ◄── Transcoder (ffmpeg)
       (SAS URL)
```

- **Design:** [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) (whiteboard: https://claude.ai/artifact/J4UqnYMb3tRP1eyTb7shKm)
- **Plan and progress:** [docs/PLAN.md](docs/PLAN.md)

## Running

Needs Docker, the .NET 10 SDK and Node 22+.

```bash
docker compose up --build
```

| What | URL |
|---|---|
| App | http://localhost:8080 *(from Phase 2)* |
| Aspire dashboard (logs, traces) | http://localhost:18888 |
| RabbitMQ UI | http://localhost:15672 (guest / guest) |
| Service health | http://localhost:8080/health, :5001, :5002, :5003 (Gateway, Identity, Catalog, Transcoder) |

Right now (Phase 0) the services are empty shells: they start, answer `/health` and send telemetry to the dashboard. See [docs/PLAN.md](docs/PLAN.md) for progress.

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

Needs Docker, the .NET 10 SDK and Node 24 (LTS).

```bash
docker compose up --build
```

| What | URL |
|---|---|
| App | http://localhost:8080 |
| Aspire dashboard (logs, traces) | http://localhost:18888 |
| RabbitMQ UI | http://localhost:15672 (guest / guest) |
| Service health | http://localhost:8080/health, :5001, :5002, :5003 (Gateway, Identity, Catalog, Transcoder) |

Right now (Phase 2) you can register, log in and see your name at http://localhost:8080. Videos come in the next phases; see [docs/PLAN.md](docs/PLAN.md) for progress.

Frontend with hot reload: start the stack, then `cd frontend && npm install && npm run dev` and open http://localhost:5173 (Vite sends `/api` to the gateway).

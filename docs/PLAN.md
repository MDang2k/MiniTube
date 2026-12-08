# Build plan

Work through the phases in order. Each phase ends with something you can run and see, and a **Done when** check. Tick the boxes as you go.

Each phase also has a **Learn** line: the microservices idea to understand before moving on. Building the feature is half the work; the other half is the experiment.

---

## Phase 0: Foundations
- [x] Architecture, contracts and decisions written down (`docs/ARCHITECTURE.md`)
- [x] `docker-compose.yml` with the infrastructure: Postgres (two databases), RabbitMQ, Azurite, Aspire dashboard
- [x] `MiniTube.slnx` with empty projects: `src/Gateway`, `src/Identity`, `src/Catalog`, `src/Transcoder`, `src/Contracts`, `src/ServiceDefaults`
- [x] `ServiceDefaults`: one extension method `AddServiceDefaults()` that adds OpenTelemetry (traces, metrics, logs → OTLP), health checks at `/health`, and JSON console logging. Every service calls it (plus `MapDefaultEndpoints()` to map `/health`).
- [x] A Dockerfile per service (multi-stage: `sdk` image to build, `aspnet` image to run), added to `docker-compose.yml`
- [x] GitHub Actions: `dotnet build` + `dotnet test` on pushes to `main` and on pull requests

**Done when:** `docker compose up --build` starts everything, every service answers `/health`, and the services show up in the Aspire dashboard at http://localhost:18888.
**Learn:** each service is its own deployable process with its own config, and you only see what's happening through telemetry.

## Phase 1: Identity service
- [x] ASP.NET Core Identity with EF Core on `identity_db`; migrations applied at startup
- [x] `POST /api/auth/register`, `POST /api/auth/login`, `GET /api/auth/me`
- [x] JWTs signed with an RSA key (generated on first run and saved to a volume)
- [x] `/.well-known/openid-configuration` and `/.well-known/jwks.json`, so other services can use the standard `AddJwtBearer` with `Authority = http://identity:8080`
- [x] Integration tests with Testcontainers (real Postgres): register → login → `/me`, plus 409, 401 and JWKS-only validation

**Done when:** you can register and log in with curl against Identity directly (http://localhost:5001; the gateway routes it from Phase 2), and paste the token into jwt.io to see the claims.
**Learn:** asymmetric signing. Identity holds the private key; everyone else only needs the public key, so nobody calls Identity per request.

## Phase 2: Gateway + frontend shell
- [x] YARP routes from `ARCHITECTURE.md`, configured in `appsettings.json` (`/api/auth/*` and the frontend now; the others arrive with their services)
- [x] `frontend/`: Vite `react-ts` template, `strict: true`, React Router, TanStack Query
- [x] Hand-written API types (`src/api/types.ts`) and one small typed `fetch` wrapper that adds the token
- [x] Register and login pages; keep the token in memory + `sessionStorage`; a "logged in as …" header
- [x] Frontend container (build with Node, serve the static files with nginx) behind the gateway

**Done when:** http://localhost:8080 shows the app, and you can register, log in and see your name.
**Learn:** a single entry point. The browser knows one origin; the gateway decides which service answers.

## Phase 3: Catalog service
- [x] EF Core on `catalog_db`: `Video` entity with the fields from the video response
- [x] JWT validation using Identity's public key; owner id and name copied from the token
- [x] `POST /api/videos` returns a SAS upload URL (Azure.Storage.Blobs, write-only, 15 minutes)
- [x] `GET /api/videos`, `GET /api/videos/{id}`, `GET /api/me/videos`
- [x] Containers `uploads` (private) and `media` (public read) and Azurite CORS created at startup
- [x] Integration tests (Testcontainers: Postgres + Azurite)

**Done when:** with curl (through the gateway at http://localhost:8080), you can create a video, `PUT` a file to the returned URL, and see the blob in Azurite with `dotnet run scripts/list-blobs.cs`.
**Learn:** database per service, and data copied on purpose (owner name) instead of joined across services.

## Phase 4: Upload from the browser
- [ ] Upload page: title, description, file picker
- [ ] Direct `PUT` to the SAS URL with `XMLHttpRequest` (fetch has no upload progress) and a progress bar; header `x-ms-blob-type: BlockBlob`
- [ ] Then `POST /api/videos/{id}/uploaded` (for now it only sets `Queued`)
- [ ] "My videos" page showing the status of each upload

**Done when:** you upload a video in the browser and it appears as `Queued` under My videos.
**Learn:** the valet key pattern: hand out short-lived, narrow permission instead of proxying large data.

## Phase 5: Messaging and transcoding
- [ ] Wolverine + RabbitMQ in Catalog and Transcoder; Wolverine's Postgres outbox in Catalog
- [ ] `/uploaded` now sends `TranscodeVideo` in the same transaction as the status change
- [ ] Transcoder: a Worker Service with ffmpeg in its image; handler downloads, transcodes (480p MP4 + thumbnail), uploads to `media`, publishes `VideoTranscoded` or `VideoTranscodingFailed`
- [ ] Catalog handles both events and updates the status
- [ ] Follow one upload as a single trace across Catalog → RabbitMQ → Transcoder → Catalog in the dashboard

**Done when:** an uploaded video ends up `Ready` with a thumbnail, with no manual steps.
**Learn:** commands vs. events, and why the outbox matters. Try it: stop RabbitMQ, upload, start RabbitMQ again; the message still goes out.

## Phase 6: Browse and watch
- [ ] Home page: grid of `Ready` videos with thumbnails (TanStack Query, paging)
- [ ] Watch page: `<video>` with `/media/{id}/480p.mp4`; seeking works through the gateway
- [ ] My videos polls every few seconds while anything is `Queued`, then stops

**Done when:** the full MVP works: register, log in, upload, wait, watch. 🎉
**Learn:** eventual consistency in the UI: the status catches up a few seconds after the work is done.

## Phase 7: Break it on purpose
- [ ] Upload a file that isn't a video → status `Failed` with a readable reason
- [ ] Retry policy for transient errors (storage timeout) and a dead-letter queue for poison messages; look at both in the RabbitMQ UI (http://localhost:15672)
- [ ] Make handlers idempotent: deliver the same `VideoTranscoded` twice and nothing breaks
- [ ] `docker compose up --scale transcoder=3`, upload five videos, watch them spread across the workers
- [ ] Kill a transcoder mid-job (`docker kill`) and check that the job is retried
- [ ] Stop Identity: logged-in users can still browse, watch and upload
- [ ] One end-to-end test that runs the whole flow against the Compose stack

**Done when:** you can explain what happens in each failure above, and the system recovers from it by itself.
**Learn:** failure is the normal case in distributed systems; this phase is the real point of the project.

---

## After the MVP (Tier 2, one at a time)

Each one adds one new idea. Pick in any order.

| Feature | New idea |
|---|---|
| HLS with 240p / 480p / 720p | Fan-out into parallel jobs and gathering the results (a small saga) |
| Comments service | Adding a service without touching the others |
| Likes and view counts | High-volume writes, batching, eventual consistency |
| Search service (e.g. Postgres full-text or Meilisearch) | CQRS: a read model built from events |
| Notifications ("your video is ready") | A service that only reacts to events; push to the browser with SignalR |
| Write the docker-compose by hand vs. try .NET Aspire | Compare what Aspire automates |

**Tier 3 (stretch):** channels and subscriptions, deleting a video everywhere (a saga with compensating steps), simple recommendations.

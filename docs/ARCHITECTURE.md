# Architecture

Whiteboard with the diagram: https://claude.ai/artifact/J4UqnYMb3tRP1eyTb7shKm

## Services

| Service | Owns | Talks to |
|---|---|---|
| **Gateway** (YARP) | nothing | routes `/api/auth/*` → Identity, `/api/videos/*` and exactly `/api/me/videos` → Catalog, `/media/*` → Azurite `media` container, everything else → frontend. Routes live in `src/Gateway/appsettings.json`; each is added in the phase that first needs it (live now: auth, videos, my videos, frontend) |
| **Identity** | `identity_db` (users) | nobody. Signs JWTs with an RSA private key and publishes the public key at `/.well-known/jwks.json` |
| **Catalog** | `catalog_db` (videos) | Azurite (creates SAS upload URLs), RabbitMQ (sends commands, consumes events). Validates JWTs with Identity's public key. |
| **Transcoder** | nothing (stateless) | RabbitMQ (consumes commands, publishes events), Azurite (reads originals, writes renditions) |
| **Frontend** | nothing | only the gateway (static React build served by nginx; in dev, Vite proxies `/api` to the gateway) |

Rules that make this microservices and not a distributed monolith:
- A service reads and writes **only its own database**. No shared tables, no cross-database queries.
- **No synchronous calls between services while handling a request.** Catalog never calls Identity: it validates tokens with the cached public key and copies `sub` and `name` from the token into its own `Videos` rows.
- Work that crosses services goes over **RabbitMQ**: commands (one receiver) and events (anyone may subscribe).
- Sending a message and changing the database happen in **one transaction**, using Wolverine's outbox on Postgres.

## Upload flow

1. `POST /api/videos` (Catalog): creates the video row with status `PendingUpload` and returns a write-only SAS URL (the Upload URL) for `uploads/{videoId}` that expires after 15 minutes. One per video; if it expires unused, the video stays `PendingUpload` (no cleanup in the MVP).
2. The browser `PUT`s the file **directly to Azurite** with that URL. The file never passes through our services.
3. `POST /api/videos/{id}/uploaded` (Catalog): checks that the blob exists, sets status to `Queued`, and sends `TranscodeVideo` in the same transaction.
4. Transcoder: downloads the original, runs ffmpeg (480p H.264 MP4 + JPEG thumbnail), uploads `media/{videoId}/480p.mp4` and `media/{videoId}/thumb.jpg`, then publishes `VideoTranscoded`. On a bad file it publishes `VideoTranscodingFailed`.
5. Catalog consumes the event and sets the status to `Ready` or `Failed`.
6. The frontend plays `/media/{videoId}/480p.mp4`. The gateway proxies it to Azurite, which supports range requests, so seeking works.

Video status: `PendingUpload → Queued → Ready | Failed`

## API

All JSON. 🔒 = needs `Authorization: Bearer <jwt>`.

**Identity**
| Method | Path | Body | Returns |
|---|---|---|---|
| POST | `/api/auth/register` | `{ email, password, displayName }` | `201`; `400` validation problem; `409` email taken |
| POST | `/api/auth/login` | `{ email, password }` | `{ accessToken, expiresAt }`; `401` for unknown email, wrong password or locked account (same response for all three) |
| GET 🔒 | `/api/auth/me` | | `{ id, email, displayName }`; `401` if the user no longer exists |
| GET | `/.well-known/openid-configuration` | | `{ issuer, jwks_uri }` (internal, not routed by the gateway) |
| GET | `/.well-known/jwks.json` | | public signing key (internal, not routed by the gateway) |

Rules: email unique (case-insensitive), not confirmed. Password at least 8 characters, no character-class rules. Display name 1–50 characters after trimming, not unique, can't be changed in the MVP. 5 failed logins lock the account for 5 minutes.

JWT: `RS256`, `kid` in the header. Claims `sub` (user id, a GUID v7), `name` (display name), `email`, `iss` = `minitube-identity` (a name, not a URL, so the token is the same whether it came through the gateway or not), `aud` = `minitube`, `iat`, `nbf`, `exp`, `jti`. Lifetime 1 hour, no refresh tokens in the MVP.

Signing key: RSA-2048, created by Identity on first start and saved as PEM at `Jwt:KeyPath` (Compose: the `identity-keys` volume; IDE: `src/Identity/keys/`, git-ignored). `kid` is the key's RFC 7638 thumbprint. No rotation in the MVP. Identity validates its own tokens (for `/me`) with the key in memory; other services use `AddJwtBearer` with `Authority = http://identity:8080` and fetch the public key once.

**Catalog**
| Method | Path | Body | Returns |
|---|---|---|---|
| POST 🔒 | `/api/videos` | `{ title, description }` | `201 { id, uploadUrl, uploadUrlExpiresAt }`, `Location: /api/videos/{id}`; `400` validation problem |
| POST 🔒 | `/api/videos/{id}/uploaded` | | `202` (owner only; `409` if not `PendingUpload`) *(Phase 4)* |
| GET | `/api/videos?page=1&pageSize=20` | | page of `Ready` videos, newest first |
| GET | `/api/videos/{id}` | | one video: `Ready` for anyone; any other status for its owner only, `404` for everyone else |
| GET 🔒 | `/api/me/videos?page=1&pageSize=20` | | page of the caller's videos, any status, newest first |

Rules: title 1–100 characters after trimming; description optional, up to 5,000. `page` ≥ 1, `pageSize` 1–50 (default 20); out of range → `400`. Owner id and name are copied from the token's `sub` and `name` when the video is created.

Page response: `{ "items": [video, …], "page": 1, "pageSize": 20, "totalCount": 42 }`

Video response:
```json
{ "id": "…", "title": "…", "description": "…", "ownerId": "…", "ownerName": "…",
  "status": "Ready", "error": null, "createdAt": "…",
  "videoUrl": "/media/{id}/480p.mp4", "thumbnailUrl": "/media/{id}/thumb.jpg" }
```
`videoUrl` and `thumbnailUrl` are `null` unless the status is `Ready`.

### Tokens in the browser

The frontend keeps `{ accessToken, expiresAt }` in memory and copies it to `sessionStorage`: a refresh keeps you logged in, closing the tab logs you out. Every API call sends `Authorization: Bearer …`. A `401` while logged in clears the token and goes to `/login`.

Trade-off: JavaScript can read `sessionStorage`, so an XSS bug could steal the token. An `HttpOnly` cookie would hide it from scripts, but needs CSRF protection and Identity issuing cookies. Accepted for this learning project; revisit if MiniTube ever handles real users.

## Messages

Put these in a small shared `MiniTube.Contracts` project: plain records only, no logic.

```csharp
public record TranscodeVideo(Guid VideoId, string SourceBlob);                    // command: Catalog → Transcoder
public record VideoTranscoded(Guid VideoId, string VideoBlob, string ThumbnailBlob, double DurationSeconds); // event
public record VideoTranscodingFailed(Guid VideoId, string Reason);                  // event
```

Handlers must be **idempotent**: RabbitMQ delivers at least once, so the same message can arrive twice.

## Storage

| Container | Access | Contents |
|---|---|---|
| `uploads` | private, write via SAS only | `{videoId}`: originals |
| `media` | public read | `{videoId}/480p.mp4`, `{videoId}/thumb.jpg` |

Catalog creates both containers at startup, plus a CORS rule allowing `PUT` from `http://localhost:8080` and `http://localhost:5173` (`Storage:CorsOrigins`), so the browser can upload straight to storage.

Upload URL: a SAS with only Create + Write on `uploads/{videoId}`, valid 15 minutes, no start time (avoids clock-skew failures). Catalog signs it with its own storage client (`http://azurite:10000` inside Compose) and swaps the host for `Storage:PublicBlobEndpoint` (`http://localhost:10000/devstoreaccount1`), the address the browser can reach. The signature covers account, container and blob name, not the host, so it stays valid.

To look inside Azurite: `dotnet run scripts/list-blobs.cs`.

## Local ports

Inside Compose every service listens on `8080`. The host ports are for `curl` and debugging only; the browser talks to the Gateway alone. Running a service from the IDE (`launchSettings.json`) uses the same host port.

| Service | Host port |
|---|---|
| Gateway | 8080 |
| Identity | 5001 |
| Catalog | 5002 |
| Transcoder | 5003 |
| Aspire dashboard UI / OTLP gRPC | 18888 / 4317 |
| Postgres / RabbitMQ / RabbitMQ UI / Azurite | 5432 / 5672 / 15672 / 10000 |

## Observability and health

Every service calls `AddServiceDefaults()` and `MapDefaultEndpoints()` from `src/ServiceDefaults`:
- **Logs** go to the console as JSON and to OTLP. **Traces** cover incoming ASP.NET Core requests (except `/health`) and outgoing `HttpClient` calls. **Metrics** cover ASP.NET Core, `HttpClient` and the .NET runtime. Libraries added later (EF Core, Npgsql, Wolverine) add their own instrumentation in the phase that brings them in.
- Configuration uses the standard OpenTelemetry variables: `OTEL_SERVICE_NAME` (the name in the dashboard) and `OTEL_EXPORTER_OTLP_ENDPOINT` (`http://dashboard:18889` in Compose, `http://localhost:4317` from the IDE). Without an endpoint nothing is exported.
- **`/health`** means "the process is up" (liveness). A service adds a check for a dependency (Postgres, RabbitMQ, Azurite) in the phase where it starts using that dependency.

## Decisions

| Decision | Chosen | Alternative considered | Why |
|---|---|---|---|
| Local orchestration | Docker Compose | .NET Aspire | Learn networking and configuration by hand; use the standalone Aspire dashboard for traces |
| Messaging library | Wolverine (MIT) | MassTransit, raw RabbitMQ.Client | MassTransit v9 needs a paid license; Wolverine includes the outbox, retries and sagas |
| Upload path | Direct to storage (valet key) | Separate Upload service | How real platforms do it; large files never pass through our services |
| Identity | Our own service (ASP.NET Core Identity + JWT) | Keycloak | See how tokens are issued and validated |
| Object storage | Azurite | MinIO | MinIO no longer publishes community images; Azurite is Microsoft's official emulator |
| Frontend | React + TypeScript | Blazor | Practice TypeScript |

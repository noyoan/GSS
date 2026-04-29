# 🎮 Game Session Service (GSS)

A production-oriented Game Session Service built with **.NET 9**, **ASP.NET Core Minimal API**, **Entity Framework Core**, and **PostgreSQL** — demonstrating clean architecture, pragmatic engineering decisions, caching patterns, concurrency handling, and full observability.

---

## 🚀 Demo Highlights

- **Session Lifecycle Management:** Start and retrieve game sessions via a clean Minimal API surface.
- **Database Persistence:** Uses EF Core 9 + PostgreSQL with a unique index on `(PlayerId, GameId, Status)` to guarantee no duplicate active sessions per player-game pair.
- **Intelligent Caching:** Responses are served from `IMemoryCache` on repeated reads, with `X-Cache: Hit/Miss` headers surfaced to callers.
- **Concurrency Safety:** Duplicate session creation is rejected at the database constraint level.
- **Request Tracing:** Every request carries a `CorrelationId` that flows through logs, HTTP headers, and database records.
- **Performance Diagnostics:** A dedicated `/diagnostics/perf-test` endpoint measures cache warm-up and repeated-read throughput in milliseconds.

---

## 🛠️ Technology Stack

| Component | Choice | Rationale |
|-----------|--------|-----------|
| Framework | .NET 9 / ASP.NET Core | 
| API Style | Minimal API | 
| Database | PostgreSQL + EF Core 9 |
| Caching | `IMemoryCache` |
| Logging | Serilog | Structured logging |
| Testing | xUnit + FluentAssertions |
| Containerization | Docker + Docker Compose | 

---

## 🏁 Getting Started

### Prerequisites

- .NET 9 SDK
- Docker & Docker Compose
- PowerShell (or any shell)

### Setup and Run

**1. Clone the Repository:**

```bash
git clone https://github.com/noyoan/GSS.git
cd GSS
```

**2. Configure Connection String:** The `appsettings.json` connection string is used by the Docker environment:

```json
"ConnectionStrings": {
  "DefaultConnection": "Host=postgres;Port=5432;Database=gss;Username=postgres;Password=postgres"
}
```

**3. Start PostgreSQL and the Application via Docker:**

```bash
docker-compose up --build
```

**4. Apply EF Core Migrations:**

```powershell
dotnet ef migrations add Initial `
  --project src\GSS.Infrastructure\GSS.Infrastructure.csproj `
  --startup-project src\GSS.Api\GSS.Api.csproj

dotnet ef database update `
  --project src\GSS.Infrastructure\GSS.Infrastructure.csproj `
  --startup-project src\GSS.Api\GSS.Api.csproj `
  --connection "Host=localhost;Port=5432;Database=gamesession;Username=postgres;Password=postgres"
```

> **Note:** The `--connection` flag overrides the connection string in `appsettings.json`, which is configured for the Docker environment. Use this when running migrations from your local machine against a locally running PostgreSQL instance.

The API will start at `http://localhost:5000`. Swagger UI is available at `http://localhost:5000/swagger`.

---

## 🧪 How to Test

The API ships with **Swagger UI** (OpenAPI) available at `http://localhost:5000/swagger` once the application is running. All endpoints can be explored and executed directly from the browser — no additional tooling required.

### 1. Start a Session

Navigate to `POST /sessions/start` in Swagger UI and submit the following request body:

```json
{
  "playerId": "P123",
  "gameId": "G100"
}
```

Optionally, add an `X-Correlation-ID` header value to trace the call end-to-end.

**Response (`201 Created`):**

```json
{
  "sessionId": "550e8400-e29b-41d4-a716-446655440000",
  "startedAt": "2024-01-15T10:30:00Z",
  "status": "Active",
  "correlationId": "my-tracking-id-123"
}
```

### 2. Retrieve a Session (with Cache Headers)

Navigate to `GET /sessions/{sessionId}` in Swagger UI and paste the `sessionId` returned from step 1.

| Step | Action | Expected Result |
|------|--------|-----------------|
| 1st call | `GET /sessions/{sessionId}` | `200 OK` — `X-Cache: Miss` (database query) |
| 2nd call | `GET /sessions/{sessionId}` | `200 OK` — `X-Cache: Hit` (served from cache) |
| After 60s | `GET /sessions/{sessionId}` | `200 OK` — `X-Cache: Miss` (TTL expired, re-queries DB) |

The `X-Cache` header is visible in the **Response Headers** section of Swagger UI after each call.

### 3. Duplicate Session Prevention

Using `POST /sessions/start` in Swagger UI, repeat the same request body with the same `playerId` and `gameId` values:

| Step | Action | Body | Expected Result |
|------|--------|------|-----------------|
| 1st | `POST /sessions/start` | `{"playerId":"P1","gameId":"G1"}` | `201 Created` |
| Retry | `POST /sessions/start` | `{"playerId":"P1","gameId":"G1"}` | `200 OK` — existing session returned (idempotent) |
| Conflict | `POST /sessions/start` (different player, same game slot) | `{"playerId":"P2","gameId":"G1"}` | `409 Conflict` (DB constraint enforced) |

### 4. Performance Diagnostic

Navigate to `GET /diagnostics/perf-test` in Swagger UI and set the `iterations` query parameter (e.g. `5000`).

**Response:**

```json
{
  "iterations": 5000,
  "elapsedMs": 87,
  "averageMs": 0.0174
}
```

Use this endpoint to validate cache warm-up behavior and measure throughput under repeated reads.

---

## ⚙️ Key Implementation Files

| File | Description |
|------|-------------|
| `Program.cs` | Application entry point, DI wiring, middleware pipeline |
| `SessionEndpoints.cs` | Minimal API route definitions for session operations |
| `SessionService.cs` | Business logic — session creation, retrieval, caching |
| `ISessionService.cs` | Interface defining the application service contract |
| `AppDbContext.cs` | EF Core DbContext with unique index configuration |
| `CorrelationMiddleware.cs` | Reads/generates `X-Correlation-ID` and enriches logs |
| `Session.cs` | Core domain entity with `SessionStatus` enum |

---

## 🔗 Resources

- [AspNetCoreStripeIdempotency - Repo](https://github.com/Konstantinos-Val/AspNetCoreStripeIdempotency)
- [Idempotency Article](https://www.c-sharpcorner.com/article/implement-idempotent-apis-in-asp-net-core/)
- [Refactoring Guru](https://refactoring.guru/design-patterns/csharp)
- [Docker](https://www.docker.com/blog/how-to-use-the-postgres-docker-official-image/)
- [Clean Architecture](https://dev.to/nikhilwagh/clean-architecture-in-net-10-patterns-that-actually-work-in-production-2025-guide-36b0)

# PayFlow

A small **Order & Payment service** built with C# / ASP.NET Core.

Orders and payments are persisted in **MySQL** (via EF Core), and payment
requests are made **idempotent** using a dedicated key store so a retried
request can never double-charge a customer.

> 🚧 Work in progress — see the commit history for how it's coming together.

## Stack

- .NET 8 (ASP.NET Core Web API, controllers)
- Entity Framework Core + MySQL
- DynamoDB (idempotency key store)
- Docker / Docker Compose
- xUnit (unit + integration tests)

## API docs & health

- Interactive API docs (Swagger UI) at `/swagger` in development.
- Liveness/readiness probe at `/health` (also verifies MySQL connectivity).

## Performance

The read path is built to be fast and to scale horizontally:

- **`async`/`await` end to end** — no thread is blocked waiting on the database,
  so a small thread pool serves many concurrent requests.
- **`AsNoTracking()` on reads** — EF Core skips change-tracking bookkeeping for
  read-only queries.
- **Primary-key lookups** — `GET /orders/{id}` hits the clustered primary key
  directly.

Measured locally (`GET /orders/{id}`, 200 sequential requests, API + MySQL on
one machine):

| Metric | Latency |
|--------|---------|
| avg | ~5.6 ms |
| p50 | ~5.2 ms |
| p95 | ~7.0 ms |
| p99 | ~16 ms |

The API is stateless (idempotency/session state lives in DynamoDB and MySQL, not
in memory), so it can be scaled out behind a load balancer.

## Getting started

_Documented as the project grows._

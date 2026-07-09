# PayFlow

A small **Order & Payment service** built with C# / ASP.NET Core. Orders and
payments are persisted in **MySQL** (via EF Core); payments are made
**idempotent** using an `Idempotency-Key` header backed by a **DynamoDB** key
store, so a retried request can never double-charge a customer.

Built to mirror the kind of order/payment domain a food-delivery platform runs.

## Stack

- .NET 8 (ASP.NET Core Web API, controllers)
- Entity Framework Core + MySQL (Pomelo provider)
- DynamoDB (idempotency key store)
- Docker / Docker Compose
- xUnit — unit tests + integration tests (Testcontainers)
- Swagger / OpenAPI, health checks
- GitHub Actions CI (build + test)

## Architecture

```
        HTTP
          │
   ┌──────▼───────┐     ┌──────────────────┐     ┌──────────────┐
   │ Controllers  │────▶│  Services         │────▶│ EF Core       │──▶ MySQL
   │ (thin: HTTP) │     │  (business logic) │     │ (Orders,      │   (orders,
   └──────────────┘     │                   │     │  Payments)    │    payments)
                        │  PaymentService   │     └──────────────┘
                        │        │          │
                        │        ▼          │     ┌──────────────┐
                        │  IIdempotencyStore│────▶│ DynamoDB      │──▶ idempotency
                        └──────────────────┘      │ (IdempotencyKeys) │   keys
                                                  └──────────────┘
```

- **Controllers** only deal with HTTP (parse input, return status codes).
- **Services** hold the business logic and are unit-testable in isolation.
- **EF Core / MySQL** stores the relational order & payment data.
- **DynamoDB** stores idempotency keys for safe payment retries.

See the [Architecture Decision Records](docs/adr/README.md) for the reasoning
behind the key choices.

## Endpoints

| Method | Route | Description |
|--------|-------|-------------|
| `POST` | `/orders` | Create an order. Body: `{ "customerId": "...", "amount": 12.34 }` |
| `GET`  | `/orders/{id}` | Fetch an order by id (404 if missing) |
| `GET`  | `/orders` | List all orders, newest first |
| `POST` | `/orders/{id}/payments` | Pay for an order. Requires an `Idempotency-Key` header |
| `GET`  | `/health` | Health/readiness (verifies MySQL connectivity) |
| `GET`  | `/swagger` | Interactive API docs (development) |

### Idempotent payments

Send an `Idempotency-Key` header (a unique value per logical payment). The first
call charges the order and stores the result under that key; any repeat with the
same key returns the original result **without charging again**.

```bash
# create an order
curl -s -X POST http://localhost:8080/orders \
  -H 'Content-Type: application/json' \
  -d '{"customerId":"cust-1","amount":24.50}'

# pay for it (repeat with the same key -> same result, one charge)
curl -s -X POST http://localhost:8080/orders/<ORDER_ID>/payments \
  -H 'Idempotency-Key: 11111111-1111-1111-1111-111111111111'
```

## Running it

### With Docker Compose (recommended)

Brings up the API + MySQL + DynamoDB Local together. The API waits for MySQL to
be healthy and applies migrations on startup.

```bash
docker compose up --build
# API:     http://localhost:8080
# Swagger: http://localhost:8080/swagger
```

### Locally with `dotnet`

```bash
# start the dependencies
docker run --name payflow-mysql -e MYSQL_ROOT_PASSWORD=root \
  -e MYSQL_DATABASE=payflow -p 3306:3306 -d mysql:8
docker run --name payflow-dynamodb -p 8000:8000 -d amazon/dynamodb-local

# run the API (applies migrations on startup)
dotnet run --project src/PayFlow.Api
# Swagger: http://localhost:<port>/swagger
```

Configuration comes from `appsettings.Development.json` locally, or environment
variables in Docker (`ConnectionStrings__MySql`, `Dynamo__ServiceUrl`).

## Testing

```bash
dotnet test
```

- **Unit tests** — `PaymentService` idempotency logic with EF Core in-memory and
  a fake idempotency store. Fast, no infrastructure.
- **Integration tests** — the real API driven over HTTP via
  `WebApplicationFactory`, against a real **MySQL** and **DynamoDB Local** started
  with **Testcontainers**. Covers the full create → pay → pay-again path.

(Integration tests need Docker running.)

## Performance

The read path is built to be fast and to scale horizontally:

- **`async`/`await` end to end** — no thread blocks on the database, so a small
  thread pool serves many concurrent requests.
- **`AsNoTracking()` on reads** — EF Core skips change-tracking for read-only
  queries.
- **Primary-key lookups** — `GET /orders/{id}` hits the clustered primary key.

Measured locally (`GET /orders/{id}`, 200 sequential requests, API + MySQL on one
machine):

| Metric | Latency |
|--------|---------|
| avg | ~5.6 ms |
| p50 | ~5.2 ms |
| p95 | ~7.0 ms |
| p99 | ~16 ms |

The API is stateless (state lives in MySQL/DynamoDB, not memory), so it scales
out behind a load balancer.

## Project layout

```
src/PayFlow.Api/        the API (Controllers, Services, Data, Models, Dtos, Migrations)
tests/PayFlow.Tests/    xUnit unit + integration tests
docs/adr/               architecture decision records
Dockerfile              multi-stage build for the API image
docker-compose.yml      API + MySQL + DynamoDB
.github/workflows/      CI (build + test)
```

## Next steps (out of scope for now)

- Authentication (JWT bearer tokens).
- A real payment-provider integration (this simulates a successful charge).
- Atomic idempotency-key claim via a DynamoDB conditional write.
- Async order events via a queue (SQS / RabbitMQ).
- Observability: OpenTelemetry traces + structured logging.
- Cloud deployment (AWS ECS / Azure App Service).

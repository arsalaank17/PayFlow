# PayFlow

An order and payment service written in C# with ASP.NET Core. I built it as a
practice project to learn backend development with .NET: writing a REST API,
using Entity Framework Core with MySQL, and handling payments idempotently with
DynamoDB.

Orders and payments are stored in MySQL. Payments use an `Idempotency-Key`
header, so if the same payment request is sent twice (for example because the
network retried it), the customer is only charged once.

## Stack

- .NET 8 (ASP.NET Core Web API, controllers)
- Entity Framework Core with MySQL (Pomelo provider)
- DynamoDB, used as the idempotency key store
- Docker and Docker Compose
- xUnit for unit and integration tests (integration tests use Testcontainers)
- Swagger / OpenAPI and a health check endpoint
- GitHub Actions for CI (build and test)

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

- Controllers only deal with HTTP: they read the request and return a status code.
- Services hold the business logic and can be tested on their own.
- EF Core stores orders and payments in MySQL.
- DynamoDB stores idempotency keys so repeated payments are safe.

There are short notes on the main design decisions in [docs/adr](docs/adr/README.md).

## Endpoints

| Method | Route | Description |
|--------|-------|-------------|
| `POST` | `/orders` | Create an order. Body: `{ "customerId": "...", "amount": 12.34 }` |
| `GET`  | `/orders/{id}` | Fetch an order by id (404 if missing) |
| `GET`  | `/orders` | List all orders, newest first |
| `POST` | `/orders/{id}/payments` | Pay for an order. Requires an `Idempotency-Key` header |
| `GET`  | `/health` | Health/readiness (checks MySQL connectivity) |
| `GET`  | `/swagger` | Interactive API docs (development) |

### Idempotent payments

Send an `Idempotency-Key` header with a unique value for each payment. The first
request charges the order and saves the result under that key. If the same key is
sent again, the saved result is returned and no second charge happens.

```bash
# create an order
curl -s -X POST http://localhost:8080/orders \
  -H 'Content-Type: application/json' \
  -d '{"customerId":"cust-1","amount":24.50}'

# pay for it (send the same key again and you get the same result, one charge)
curl -s -X POST http://localhost:8080/orders/<ORDER_ID>/payments \
  -H 'Idempotency-Key: 11111111-1111-1111-1111-111111111111'
```

## Running it

### With Docker Compose (easiest)

Starts the API, MySQL, and DynamoDB Local together. The API waits for MySQL to be
ready and applies its migrations on startup.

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

Configuration comes from `appsettings.Development.json` when running locally, or
from environment variables in Docker (`ConnectionStrings__MySql`,
`Dynamo__ServiceUrl`).

## Testing

```bash
dotnet test
```

- Unit tests check the `PaymentService` idempotency logic using EF Core's
  in-memory provider and a fake idempotency store, so they need no infrastructure
  and run fast.
- Integration tests run the real API over HTTP (with `WebApplicationFactory`)
  against a real MySQL and DynamoDB Local started by Testcontainers. They cover
  the full create, pay, and pay-again path.

Integration tests need Docker running.

## Performance

I measured `GET /orders/{id}` on my own machine (API and MySQL on the same box),
sending 200 requests one after another:

| Metric | Latency |
|--------|---------|
| avg | ~5.6 ms |
| p50 | ~5.2 ms |
| p95 | ~7.0 ms |
| p99 | ~16 ms |

The read path is quick because the code is async (a thread is not blocked waiting
on the database), reads use `AsNoTracking()` (EF Core skips change tracking for
read-only queries), and lookups are by primary key. The API keeps no state in
memory, so more copies of it could run behind a load balancer.

## Project layout

```
src/PayFlow.Api/        the API (Controllers, Services, Data, Models, Dtos, Migrations)
tests/PayFlow.Tests/    xUnit unit and integration tests
docs/adr/               architecture decision records
Dockerfile              multi-stage build for the API image
docker-compose.yml      API + MySQL + DynamoDB
.github/workflows/      CI (build and test)
```

## Things I would add next

- Authentication (JWT bearer tokens).
- A real payment-provider integration (right now a charge is simulated).
- An atomic idempotency-key claim using a DynamoDB conditional write.
- Order events on a queue (SQS or RabbitMQ).
- Better observability (structured logging, OpenTelemetry traces).
- A cloud deployment (AWS ECS or Azure App Service).

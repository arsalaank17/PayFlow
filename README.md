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

## Getting started

_Documented as the project grows._

# 3. Two data stores: MySQL for orders/payments, DynamoDB for idempotency keys

Date: 2026-06-29

## Status

Accepted

## Context

The service has two quite different data needs:

1. **Orders and payments**: structured, related records with money amounts and
   statuses, that we want to query in various ways (by id, list, and potentially
   by customer or status later).
2. **Idempotency keys**: a simple "given this key, what response did we return?"
   lookup, written once and read on retries.

Forcing both into one store would compromise one of them.

## Decision

Use **MySQL** (via EF Core) for orders and payments. A relational store gives us
schema, precise `decimal` money columns, relationships, and flexible queries.

Use **DynamoDB** for the idempotency keys. It is a key-value store built for
fast, single-key reads and writes that scales horizontally without query
planning.

## Consequences

- Each workload uses the store that fits it best ("right tool per job").
- Two stores to run and reason about (mitigated locally by Docker Compose:
  MySQL + DynamoDB Local come up together).
- Clear separation: transactional business data in MySQL, retry/idempotency
  bookkeeping in DynamoDB. Neither store is bent out of shape to serve the other.
- Maps directly to the kind of polyglot persistence used in high-throughput
  order/payment systems.

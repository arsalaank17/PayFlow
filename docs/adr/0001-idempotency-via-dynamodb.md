# 1. Idempotent payments via an Idempotency-Key and a DynamoDB key store

Date: 2026-06-29

## Status

Accepted

## Context

Payment requests travel over unreliable networks. If a client sends "pay for
order X", the charge succeeds, but the response is lost, the client will retry.
Without protection, the retry charges the customer a second time. For a payment
service this is a serious correctness and trust problem.

We need a way to make paying for an order **idempotent**: repeating the same
logical request must not charge more than once, and must return the same result.

## Decision

Clients attach a unique **`Idempotency-Key`** header to each payment request. The
service:

1. Looks the key up in a store. If present, it returns the stored result without
   charging again.
2. If absent, it performs the charge, then stores the result under the key.

The keys and their stored responses live in **DynamoDB**, in a dedicated
`IdempotencyKeys` table (partition key = the idempotency key). The read is
**strongly consistent** so a fast retry cannot observe a stale "missing" state.

The store is hidden behind an `IIdempotencyStore` interface so the payment logic
does not depend on DynamoDB directly.

## Consequences

- Retries are safe: the customer is charged once and always gets the same
  response.
- DynamoDB is a natural fit — the access pattern is a single-key lookup, which is
  exactly what a key-value store does best, at any scale.
- The interface seam makes the payment logic unit-testable with an in-memory fake
  (no AWS needed).
- **Known limitation:** the check-then-act is not atomic against two *simultaneous*
  requests carrying the same key (a rare race). A future hardening is a DynamoDB
  conditional write (`attribute_not_exists`) to claim the key atomically before
  charging.

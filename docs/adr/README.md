# Architecture Decision Records

Short records of significant design decisions in PayFlow — the context, the
decision, and its consequences. Format inspired by Michael Nygard's ADRs.

| # | Decision |
|---|----------|
| [0001](0001-idempotency-via-dynamodb.md) | Idempotent payments via an Idempotency-Key and a DynamoDB key store |
| [0002](0002-service-layer.md) | Business logic in a service layer, not in controllers |
| [0003](0003-mysql-and-dynamodb.md) | Two data stores: MySQL for orders/payments, DynamoDB for idempotency keys |

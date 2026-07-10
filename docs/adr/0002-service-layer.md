# 2. Business logic in a service layer, not in controllers

Date: 2026-06-26

## Status

Accepted

## Context

The API needs a place for business logic (creating orders, processing payments).
Two common options: put it directly in controllers, or extract it into a
separate service layer. Controllers are coupled to HTTP (requests, responses,
status codes), which makes logic embedded in them awkward to test and reuse.

## Decision

Keep controllers **thin**: they parse HTTP input, call a service, and translate
the result into status codes. All business logic lives in **services**
(`OrderService`, `PaymentService`) behind interfaces (`IOrderService`,
`IPaymentService`), registered in the DI container.

## Consequences

- The logic is **unit-testable without HTTP or a real database**. We test
  `PaymentService` directly with a fake store and in-memory EF Core.
- Controllers stay small and readable; there is little logic in them to break.
- Depending on interfaces (not concrete classes) lets DI swap implementations and
  makes mocking trivial.
- There is a small amount of extra indirection (an interface and a class per
  concern). It is a worthwhile trade for testability and clarity, and it is the
  idiomatic enterprise .NET structure.

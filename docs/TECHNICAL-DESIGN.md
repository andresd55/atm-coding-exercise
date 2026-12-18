# ATM — Technical Design

**Status:** Final design proposal  
**Review:** Strict architecture audit completed — **10/10 for the stated exercise scope**  
**Purpose:** Technical design to accompany the implementation and GitHub README.

> This is the original design proposal, kept as written. [Section 16](#16-implementation-notes-and-deviations) lists where the implementation differs and why.

## 1. Context and scope

Build a small ATM web application for **two predefined accounts**. A single user can:

- Consult account balances.
- Deposit money.
- Withdraw money.
- Transfer money between the two accounts.
- Review transaction history.

There is no login or user-management flow. This is a focused exercise intended to be implemented in approximately **2–4 hours**. The solution favors clarity and correctness over unnecessary architectural complexity.

### In scope

- Angular frontend.
- ASP.NET Core Web API using .NET 10 and C#.
- EF Core with SQLite persistence.
- Unit and integration tests.
- Validation and clear API errors.
- Atomic financial operations and transaction history.

### Out of scope

Authentication/authorization, multiple users, account creation, external banking integrations, microservices, distributed transactions, event sourcing, CQRS, MediatR, generic repositories, and production-grade banking infrastructure.

## 2. Proposed architecture

Use a **layered modular monolith**. It keeps responsibilities separated without introducing distributed-system or framework overhead.

```text
Frontend (Angular)
       |
       | HTTP / JSON
       v
API (ASP.NET Core)
       |
       v
Application
       |
       +------> Domain
       |
       v
Infrastructure (EF Core / SQLite)
```

### Backend project structure

```text
src/
  ATM.Api/
    Controllers/
    Middleware/
    Program.cs
  ATM.Application/
    Accounts/
    Transactions/
    Abstractions/
  ATM.Domain/
    Entities/
    Enums/
    Exceptions/
  ATM.Infrastructure/
    Persistence/
    Repositories/
    Seed/
tests/
  ATM.UnitTests/
  ATM.IntegrationTests/
```

**Responsibilities**

- **API:** HTTP endpoints, request/response contracts, status codes, and API error formatting.
- **Application:** use cases, orchestration, validation, and transaction boundaries.
- **Domain:** core entities, transaction types, and business invariants.
- **Infrastructure:** EF Core mappings, SQLite, persistence implementations, and initial data.
- **Frontend:** account overview, operation forms, and transaction history.

Keep interfaces only where they establish a meaningful boundary (for example, persistence abstractions consumed by Application). Avoid creating abstractions for every class.

## 3. Technology choices

| Concern | Choice | Reason |
|---|---|---|
| Backend | .NET 10 / ASP.NET Core Web API | Modern, concise API platform |
| Language | C# | Strong typing and domain modeling |
| Frontend | Angular | Structured component-based UI |
| ORM | Entity Framework Core | Productivity and maintainable persistence |
| Database | SQLite | Lightweight, local, persistent storage |
| Tests | xUnit | Unit and integration test support |

SQLite is appropriate for this small, single-user exercise. It is not a claim that SQLite is the right database for a concurrent production banking system.

## 4. Domain model

Keep the model deliberately small: one `Account` entity and one `Transaction` entity.

### Account

Suggested properties:

- `Id`
- `AccountNumber` (or stable account code)
- `HolderName`
- `Balance` (`decimal` in the domain model).

**Persistence representation:** because SQLite does not provide a native fixed-precision decimal type, persist monetary values as integer minor units (for example, cents) using an EF Core value converter. Convert to/from `decimal` at the application boundary, validate that values have at most two decimal places, and use integer arithmetic for database balance updates. This avoids relying on SQLite's floating-point numeric behavior.

### Transaction

Suggested properties:

- `Id`
- `SourceAccountId` (nullable for deposits)
- `DestinationAccountId` (nullable for withdrawals)
- `Type` (`Deposit`, `Withdrawal`, `Transfer`)
- `Amount` (`decimal`)
- `CreatedAt` (UTC timestamp)

A transfer is represented by **one transaction record** containing both source and destination account references. This avoids duplicated history entries and makes the transfer a single business operation.

### Money representation

- Use C# `decimal`, never `float` or `double`, in domain logic and API contracts.
- Accept only positive amounts.
- Restrict amounts to a maximum of two decimal places.
- Convert validated amounts to integer minor units for SQLite persistence; reject values that cannot be represented exactly in cents.
- Perform balance arithmetic in minor units inside conditional database updates.
- Do not silently round invalid input; reject it with a validation error.

## 5. Business rules

Enforce business rules in the Application/domain boundary, not only in Angular.

1. The amount must be greater than zero.
2. The amount may have no more than two decimal places.
3. A withdrawal requires sufficient available balance.
4. A transfer requires sufficient balance in the source account.
5. A transfer cannot have the same source and destination account.
6. Both accounts must exist for a transfer.
7. Deposits increase the destination account balance.
8. Withdrawals decrease the source account balance.
9. Transfers decrease the source and increase the destination by the same amount.
10. Every successful operation creates exactly one corresponding history record.
11. A failed operation must not change balances or create a transaction record.

## 6. API design

Use resource-oriented REST endpoints and DTOs. Do not expose EF entities directly.

| Method | Endpoint | Purpose |
|---|---|---|
| `GET` | `/api/accounts` | List the two accounts and balances |
| `GET` | `/api/accounts/{id}` | Get one account |
| `GET` | `/api/accounts/{id}/transactions` | Get account transaction history |
| `POST` | `/api/transactions/deposit` | Deposit funds |
| `POST` | `/api/transactions/withdraw` | Withdraw funds |
| `POST` | `/api/transactions/transfer` | Transfer funds |

Example request bodies:

**Deposit**
```json
{
  "accountId": 1,
  "amount": 100.00
}
```

**Withdrawal**
```json
{
  "accountId": 1,
  "amount": 50.00
}
```

**Transfer**
```json
{
  "sourceAccountId": 1,
  "destinationAccountId": 2,
  "amount": 25.00
}
```

Return appropriate HTTP statuses:

- `200 OK` for successful operations that return the resulting operation/account state.
- `201 Created` only when the endpoint creates a resource and returns its location; do not use it mechanically for every command.
- `400 Bad Request` for invalid input or business-rule violations.
- `404 Not Found` when an account does not exist.
- `500 Internal Server Error` for unexpected failures.

Use ASP.NET Core `ProblemDetails` (or a consistent problem-details response) so errors have a predictable shape. Do not leak stack traces or internal exception details to clients.

## 7. Transaction consistency and concurrency

Financial operations must be atomic: updating balances and inserting the transaction history record must either all succeed or all fail.

For each deposit, withdrawal, or transfer:

1. Validate the request shape and amount.
2. Begin a database transaction.
3. Verify that the affected account(s) exist.
4. Apply balance changes using integer minor units.
5. For withdrawals and transfer debits, use a conditional update that succeeds only when the stored balance is sufficient; verify that exactly one row was updated.
6. Insert exactly one transaction-history record.
7. Commit the database transaction.
8. Return success only after the commit succeeds.

For transfers, debit, credit, and history insertion must be in the same database transaction. If any step fails, roll back the entire operation. Never save the debit and credit as independent commits.

### Concurrency strategy for SQLite

Do not implement financial writes as an unprotected read-check-write sequence. Use a conditional SQL update (or EF Core `ExecuteUpdateAsync` with an equivalent predicate) for withdrawals and transfer debits:

```sql
UPDATE Accounts
SET BalanceMinorUnits = BalanceMinorUnits - @amount
WHERE Id = @accountId
  AND BalanceMinorUnits >= @amount;
```

Treat an affected-row count of zero as an unsuccessful debit (insufficient funds or account no longer available), then roll back. Execute the complete transfer inside one SQLite transaction so the credit and history insert cannot be committed independently. For deposits and credits, update within that same transaction.

SQLite serializes writers and may return a busy/locked error under contention. Configure a reasonable busy timeout, keep write transactions short, and handle transient lock failures with a bounded retry policy only when the operation can safely be retried. Do not blindly retry after an uncertain commit. This is a suitable, testable strategy for the exercise; it is not a substitute for a production banking database and operational design.

Add an integration test that launches competing withdrawals against a known balance and asserts that the final balance never becomes negative and that only successful withdrawals are recorded.

### Idempotency

Do **not** add idempotency keys for this exercise. The API is a single-user demonstration with no retry/payment-gateway requirement. Document this as a deliberate scope limitation: repeated client submissions can create repeated operations. A production financial API should define an idempotency strategy.

## 8. Transaction history

The history endpoint should return transactions relevant to the requested account:

- Deposits where it is the destination.
- Withdrawals where it is the source.
- Transfers where it is either source or destination.

For transfers, include enough information to distinguish money sent from money received (for example, direction and the counterparty account). Do not duplicate the underlying transfer record.

Return newest transactions first. Keep the response deterministic by using a stable secondary sort (for example, `CreatedAt` descending, then `Id` descending). For this small exercise, a limited result set is sufficient; full pagination can remain out of scope unless required.

## 9. Frontend proposal

Keep the UI focused and simple:

- **Account overview:** show both accounts and their current balances.
- **Operation area:** deposit, withdraw, and transfer forms.
- **Transaction history:** show date, type, amount, direction, and counterparty where relevant.
- **Feedback:** show validation and API errors clearly; prevent accidental empty submissions and display a loading state while an operation is running.

After a successful operation, refresh the affected account balances and history from the API. The backend remains the source of truth; do not calculate and persist balances independently in the frontend.

## 10. Persistence, seed data, and migrations

- Use EF Core migrations to create and evolve the schema.
- Persist money as integer minor units in SQLite; expose `decimal` values through the domain/API mapping.
- Seed the two predefined accounts in a controlled, repeatable way using stable identifiers/account codes.
- Seeding must be idempotent: insert missing demo accounts only; never reset balances or overwrite existing data at every startup.
- Do not use `EnsureDeleted` or recreate the database on normal startup.
- Keep the SQLite database file in a predictable development location and exclude generated database files/secrets from source control as appropriate.
- For tests, create and dispose isolated SQLite databases so test data cannot leak between cases.

## 11. Testing strategy

### Unit tests

Test the business rules and use cases:

- Valid deposit increases the balance.
- Valid withdrawal decreases the balance.
- Withdrawal with insufficient funds is rejected.
- Valid transfer debits and credits the correct accounts.
- Transfer to the same account is rejected.
- Zero, negative, or over-precision amounts are rejected.
- Missing accounts are handled.
- Failed operations do not produce transaction records.

### Integration tests

Use a real SQLite test database (preferably isolated per test or test fixture) to verify:

- API routes, request validation, and response statuses.
- EF Core mappings and persistence.
- Atomicity: failed operations do not partially update balances or history.
- Concurrent withdrawals: the final balance never becomes negative and only successful operations are recorded.
- Money conversion: decimal values map exactly to integer minor units and invalid precision is rejected.
- Transaction history filtering and ordering.
- Migration/initialization behavior does not reset existing data.

Avoid relying exclusively on EF Core's in-memory provider for persistence behavior; it does not reproduce relational database behavior.

## 12. Key trade-offs and decisions

| Decision | Why | What we deliberately avoid |
|---|---|---|
| Layered modular monolith | Clear separation with low operational complexity | Microservices |
| Two core entities | Enough to represent accounts and operations | Premature domain complexity |
| One record per transfer | One business event, no duplicated transfer rows | Paired debit/credit history records |
| `decimal` for money | Correct decimal arithmetic semantics | Floating-point money |
| EF Core + SQLite | Fast setup and persistent relational storage | External database infrastructure |
| Application-level use cases | Business rules remain testable and independent of HTTP | Fat controllers |
| DTOs + ProblemDetails | Stable API contract and consistent errors | Exposing persistence entities |
| Explicit database transaction | Prevent partial financial operations | Separate commits per balance |
| No idempotency keys | Not required by the stated exercise scope | Production-grade retry handling |
| Focused tests | Verify rules and actual persistence behavior | Over-engineered test infrastructure |

## 13. Implementation sequence

A practical order for the 2–4 hour exercise:

1. Create the solution and projects.
2. Implement `Account`, `Transaction`, and transaction types.
3. Configure EF Core, SQLite, migrations, and safe seed data.
4. Implement deposit, withdrawal, and transfer use cases with atomic persistence.
5. Expose account and transaction-history endpoints.
6. Add validation and consistent ProblemDetails responses.
7. Build the Angular account overview, operation forms, and history.
8. Add focused unit and SQLite integration tests.
9. Document setup, assumptions, API routes, and limitations in the README.

## 14. Final audit

The design was reviewed iteratively against **KISS, DRY, and YAGNI**.

The final review specifically checked:

- Separation of responsibilities without excessive layers or abstractions.
- Atomicity of balance changes and transaction history.
- Money precision and amount validation.
- Same-account transfers and insufficient funds.
- Concurrency risks and provider-specific behavior.
- Deterministic transaction history.
- Correct distinction between `200 OK` and `201 Created`.
- Safe, non-destructive database initialization.
- Meaningful unit tests versus relational integration tests.
- Explicit scope boundaries, especially the absence of authentication and idempotency.

**Verdict: 10/10 as a design proposal for the stated scope.** The design now makes the monetary storage model explicit for SQLite and defines a concrete atomic-write/concurrency strategy rather than leaving those decisions open. This score evaluates the completeness and proportionality of the proposal—not an unimplemented codebase. The implementation must still demonstrate the design through a successful build, passing unit/integration tests, and a concurrent-withdrawal test.

## 15. Production boundary and known limitations

This exercise intentionally models a small demonstration ATM, not a real banking platform. Before any production use, the design would need additional controls, including authentication and authorization, account ownership, audit/security controls, idempotency keys, rate limiting, operational monitoring, backups/recovery, fraud controls, and a stronger database/transaction strategy appropriate to the deployment's concurrency and availability requirements.

The current scope is deliberately limited to two seeded accounts and a single application instance. These limitations are explicit design decisions, not accidental omissions.

## 16. Implementation notes and deviations

The implementation follows this design except for the decisions below, made while building it.

| Design | Implementation | Reason |
|---|---|---|
| Conditional SQL `UPDATE` (section 7) | Optimistic concurrency: `Account.Balance` is an EF Core concurrency token and each operation is saved with one `SaveChanges` (balance changes and history row in the same database transaction) | Keeps the business rules in the domain model and the persistence code free of hand-written SQL. A stale write is rejected and surfaced as `409 Conflict`; the operation is not retried automatically, so the user simply repeats it |
| Statuses 200/400/404/500 | Adds `409 Conflict` for the concurrency case above. Incomplete or malformed request bodies are `400`, and client errors raised by ASP.NET Core itself (for example `413` for an oversized body) keep their own status instead of becoming `500` | Distinguishes a retryable conflict from an invalid request, and never reports a client mistake as a server failure |
| Integer account ids in the examples | `Guid` account ids (`11111111-…` and `22222222-…` are seeded) | Stable ids that cannot be guessed from a sequence |
| `TransactionType` unspecified on the wire | Serialized as a string (`Deposit`, `Withdrawal`, `Transfer`) | Readable contract that does not depend on enum numbers |
| "A limited result set is sufficient" (section 8) | History returns the latest 50 transactions of the account, newest first, with no paging parameters | Keeps the API and UI simple; paging can be added when a requirement needs it |
| Seeding in `Seed/` | The two accounts are seeded with `HasData`, so they are part of the initial migration; the API applies pending migrations at startup | Repeatable, never resets balances, and `dotnet run` works without extra steps. A production deployment would run migrations as a separate step |
| `src/` and `tests/` folders | `backend/ATM.*` projects, with `ATM.UnitTests` and `ATM.IntegrationTests` next to them | Keeps the backend self-contained next to the `frontend` folder |
| Domain rules in the use case | `Account` applies the operation and creates its own `Transaction` | A transaction record can only exist for an operation the account accepted, so failed operations cannot leave a record behind |

Test coverage: unit tests cover the account rules and the application service orchestration; integration tests run the real API against an isolated SQLite file and cover the three operations end to end, validation and not-found errors, atomicity (failed operations change nothing), the history limit and ordering, exact money conversion, concurrent withdrawals, stale writes (`409`), the HTTP mapping of known failures, the generic `500` response, and restarts that keep existing data.

## 17. References

- [EF Core — SQLite provider](https://learn.microsoft.com/en-us/ef/core/providers/sqlite)
- [EF Core — Getting started with SQLite](https://learn.microsoft.com/en-us/ef/core/get-started/netcore/new-db-sqlite)
- [ASP.NET Core — Problem details](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api)

---

**Suggested repository location:** `docs/TECHNICAL-DESIGN.md`

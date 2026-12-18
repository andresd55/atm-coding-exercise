# ATM Coding Exercise

A single-user web ATM for managing two predefined bank accounts. It supports deposits, withdrawals, transfers between the accounts, balance review, and transaction history.

The original design proposal and the trade-offs behind the implementation are in [docs/TECHNICAL-DESIGN.md](docs/TECHNICAL-DESIGN.md).

## Features

- Deposit, withdraw, and transfer between the two accounts.
- Account balances and the latest 50 transactions per account, newest first. A transfer is one record shown from both accounts (as money sent or received).
- Amounts are validated twice: the UI gives immediate feedback, and the domain enforces every rule (positive, at most two decimals, sufficient funds, different accounts).
- Consistent `ProblemDetails` errors, safe against concurrent writes (HTTP 409), no internal details leaked.

## Technology

- Backend: .NET 10, ASP.NET Core Web API, EF Core, SQLite
- Frontend: Angular 22, TypeScript, signals
- Tests: xUnit v3 (unit and integration) and Vitest (frontend)
- Money: `decimal` in the domain and API; integer cents in SQLite

## Project structure

```text
backend/
  ATM.Domain/            Entities (Account, Transaction) and money rules
  ATM.Application/       Use cases, DTOs, persistence interfaces
  ATM.Infrastructure/    EF Core, SQLite mappings, migration and seed, repositories
  ATM.Api/               Controllers, error handling, composition root
  ATM.UnitTests/         Domain and use case tests
  ATM.IntegrationTests/  API tests against an isolated SQLite database
frontend/                Angular app (dashboard, account overview, operation form, history)
docs/                    Technical design
```

## Architecture

The backend is a layered modular monolith. Dependencies point inwards: `Domain` references nothing, `Application` references `Domain`, `Infrastructure` implements the `Application` interfaces, and `Api` composes everything.

- `ATM.Api` exposes REST endpoints, request contracts, and consistent `ProblemDetails` errors.
- `ATM.Application` coordinates the account and transaction use cases.
- `ATM.Domain` holds the entities and enforces the account and money rules. `Account` applies each operation and creates its own `Transaction`, so a failed operation can never leave a history record.
- `ATM.Infrastructure` implements EF Core persistence, SQLite mappings, migrations (including the seeded accounts), and repositories.

Concurrency uses optimistic locking: the account balance is an EF Core concurrency token, and the balance changes and the history record are saved in one `SaveChanges` (one database transaction). A stale write is rejected and returned as HTTP 409.

### Key decisions

| Decision | Why |
|---|---|
| Layers with persistence interfaces in `Application` | Business rules are unit-testable without a database, and EF Core stays behind a boundary. There are no generic repositories, CQRS, or mediators |
| Rules live in `Account`, not in controllers or services | One place enforces positive amounts, two decimals, sufficient funds, and different accounts; the UI only mirrors them for feedback |
| `decimal` in code, integer cents in SQLite | Exact money arithmetic; SQLite has no fixed-precision decimal type |
| One `Transaction` per transfer | A transfer is one business event; the UI derives direction and counterparty per account |
| Optimistic concurrency instead of hand-written conditional SQL | Simpler, and the same guarantee: no lost updates and no negative balances |
| History returns the latest 50 transactions | Enough for the exercise; paging can be added when needed |
| Migrations applied at startup, accounts seeded in the migration | `dotnet run` works out of the box and existing data is never reset |
| One-screen Angular app without a router | Nothing to navigate to |

More detail, including deviations from the original proposal, is in [docs/TECHNICAL-DESIGN.md](docs/TECHNICAL-DESIGN.md).

## Prerequisites

- .NET 10 SDK
- Node.js `^22.22.3`, `^24.15.0` or `>=26` (Angular 22 requirement), and npm

## Run

Open two terminals at the repository root. The commands work in any shell.

**1. API** (creates and migrates the SQLite database on first start and seeds the two accounts):

```bash
dotnet run --project backend/ATM.Api --launch-profile http
```

The API listens at `http://localhost:5089`. The database file `atm.db` is created in `backend/ATM.Api`. To start from scratch, stop the API and delete `backend/ATM.Api/atm.db*`.

**2. Angular app:**

```bash
cd frontend
npm ci
npm start
```

Open `http://localhost:4200`. The development server proxies `/api` to the API.

## Tests

From the repository root:

```bash
dotnet test backend/ATM.sln
```

```bash
cd frontend
npm test -- --watch=false
```

xUnit v3 runs on Microsoft.Testing.Platform; [global.json](global.json) opts `dotnet test` into it (.NET 10 SDK).

The integration tests start the real API against an isolated SQLite file per test. They cover the three operations end to end, validation and not-found errors, atomicity, the history limit, exact money conversion, concurrent withdrawals, stale writes, and restarts that keep existing data.

## API

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/accounts` | List accounts and balances |
| GET | `/api/accounts/{accountId}` | Get one account |
| GET | `/api/accounts/{accountId}/transactions` | Get the latest 50 transactions of the account, newest first |
| POST | `/api/transactions/deposit` | Deposit funds |
| POST | `/api/transactions/withdraw` | Withdraw funds |
| POST | `/api/transactions/transfer` | Transfer between accounts |

The seeded accounts are `11111111-1111-1111-1111-111111111111` (Checking) and `22222222-2222-2222-2222-222222222222` (Savings). Ready-to-send requests are in [ATM.Api.http](backend/ATM.Api/ATM.Api.http).

Example transfer request and response:

```json
{
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "destinationAccountId": "22222222-2222-2222-2222-222222222222",
  "amount": 25.00
}
```

```json
{
  "id": "019b2e5c-0000-7000-8000-000000000000",
  "type": "Transfer",
  "amount": 25.00,
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "destinationAccountId": "22222222-2222-2222-2222-222222222222",
  "createdAtUtc": "2026-01-15T10:30:00+00:00"
}
```

`type` is `Deposit`, `Withdrawal`, or `Transfer`. A transfer is one record that appears in the history of both accounts. In Development the OpenAPI document is served at `/openapi/v1.json`.

Successful operations return `200 OK`. Errors use `ProblemDetails`:

| Status | When |
|---|---|
| 400 | Invalid amount (zero, negative, more than two decimals, too large), insufficient funds, same source and destination, malformed or incomplete JSON |
| 404 | Account not found |
| 409 | The account was modified by another operation at the same time; retry |
| 500 | Unexpected error (no internal details are returned) |

Other client errors raised by ASP.NET Core, such as an oversized body (413) or an unsupported content type (415), keep their own status.

## Build

```bash
dotnet build backend/ATM.sln
```

```bash
cd frontend
npm run build
```

## Working with migrations

The API applies pending migrations at startup. To add a migration after changing the model:

```bash
cd backend
dotnet tool restore
dotnet ef migrations add <Name> --project ATM.Infrastructure --startup-project ATM.Api --output-dir Persistence/Migrations
```

Applying migrations at startup is a convenience for this exercise; a production deployment would run them as a separate step.

## Scope and limitations

This exercise intentionally has no authentication, account creation, idempotency keys, external banking integrations, or production banking guarantees.

- Repeated client submissions can create repeated operations, and a stale write is reported as a conflict rather than retried automatically.
- SQLite and a single application instance are assumed.
- Only the development setup is provided: the Angular dev server proxies `/api`. A deployment would serve both apps from one origin or enable CORS.
- Amounts travel as JSON numbers. Browsers use double precision, so amounts above roughly 10^13 can lose precision in the UI; the API validates every amount again, and a production API would send amounts as strings or minor units.

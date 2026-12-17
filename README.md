# ATM Coding Exercise

A single-user web ATM for managing two predefined accounts. It supports deposits, withdrawals, transfers, balance review, and transaction history.

## Technology

- Backend: .NET 10, ASP.NET Core, EF Core, SQLite
- Frontend: Angular 22, TypeScript
- Money: `decimal` in the domain and API; integer cents in SQLite

## Architecture

The backend is a layered modular monolith:

- `ATM.Api` exposes REST endpoints, request DTOs, and consistent `ProblemDetails` errors.
- `ATM.Application` coordinates account and transaction use cases.
- `ATM.Domain` enforces account and money rules.
- `ATM.Infrastructure` implements EF Core persistence, SQLite mappings, migrations, and repositories.
- `frontend` contains the Angular account overview, operation form, and transaction history.

The API uses optimistic concurrency by treating account balance as an EF Core concurrency token. A stale write becomes a controlled HTTP 409 response. EF Core saves all tracked account changes and the associated history record through one `SaveChangesAsync` call. This is the implementation's concurrency strategy; it is simpler than the conditional SQL update strategy considered in the design proposal.

## Prerequisites

- .NET 10 SDK
- Node.js supported by Angular 22 and npm

## Setup and run

### 1. Restore the local EF Core tool and initialize SQLite

From the repository root:

```powershell
Set-Location .\backend
dotnet tool restore
dotnet ef database update --project .\ATM.Infrastructure\ATM.Infrastructure.csproj --startup-project .\ATM.Api\ATM.Api.csproj
```

The migrations create the schema and seed two accounts with stable IDs and zero balances. The API does not automatically apply migrations at startup.

### 2. Run the API

In a PowerShell window, from the repository root:

```powershell
dotnet run --project .\backend\ATM.Api\ATM.Api.csproj --launch-profile http
```

The API listens at `http://localhost:5089`.

### 3. Run the Angular app

In a second PowerShell window, from the repository root:

```powershell
Set-Location .\frontend
npm ci
npm run ng -- serve --proxy-config .\src\proxy.conf.json
```

Open `http://localhost:4200`. The Angular development proxy forwards `/api` requests to the local API.

## API endpoints

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/api/accounts` | List accounts and balances |
| GET | `/api/accounts/{accountId}` | Get one account |
| GET | `/api/accounts/{accountId}/transactions?pageNumber=1&pageSize=20` | Get paged account history |
| POST | `/api/transactions/deposit` | Deposit funds |
| POST | `/api/transactions/withdraw` | Withdraw funds |
| POST | `/api/transactions/transfer` | Transfer between accounts |

Example transfer request:

```json
{
  "sourceAccountId": "11111111-1111-1111-1111-111111111111",
  "destinationAccountId": "22222222-2222-2222-2222-222222222222",
  "amount": 25.00
}
```

Successful operations return `200 OK` with the transaction DTO. Invalid operations return a `ProblemDetails` response; account-not-found errors return 404 and concurrency conflicts return 409.

## Build

From `backend`:

```powershell
dotnet build .\ATM.sln
```

From `frontend`:

```powershell
npm run build
```

## Scope and current limitations

This exercise intentionally has no authentication, account creation, idempotency keys, external banking integrations, or production banking guarantees. Repeated client submissions can create repeated operations. Automated backend unit and SQLite integration test projects have not yet been added; financial flows should be covered before treating this implementation as production software.

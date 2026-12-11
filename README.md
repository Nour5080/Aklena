# Aklena (أكلنا)

A web app that answers the daily household question: **"What do we eat today?"**

- **Catalog:** dishes from many cuisines, in Arabic and English, reviewed before publishing.
- **Personal ranking:** based on taste and how long ago you last ate each dish.
- **Party mode:** the household picks together in a shared cart, and the host decides.

> Status: Phase 1 (foundation + catalog) in progress. See [docs/02-checklist.md](docs/02-checklist.md).

## Tech

.NET 10 ASP.NET Core Web API · EF Core + SQL Server · Identity + JWT · SignalR · xUnit · React + TypeScript + Vite

## Structure

| Project | Responsibility | References |
|---|---|---|
| `src/Aklena.Domain` | Entities and business rules | nothing |
| `src/Aklena.Application` | Use cases, DTOs, interfaces | Domain |
| `src/Aklena.Infrastructure` | Database and external services | Application |
| `src/Aklena.Api` | HTTP endpoints | Application, Infrastructure |
| `client` | Web client (React) | calls the API |
| `tests/*` | Unit and integration tests | project under test |

## Run

Requires the .NET 10 SDK, SQL Server LocalDB and Node.js 24. The tests create and recreate their own `Aklena_Tests` database.

```bash
dotnet tool restore
dotnet test
```

First run only: set the secrets (kept outside the repo) and create the database.

```bash
dotnet user-secrets set "Jwt:Key" "<random text, 32+ characters>" --project src/Aklena.Api
dotnet user-secrets set "Admin:Email" "<admin email>" --project src/Aklena.Api
dotnet user-secrets set "Admin:Password" "<8+ characters>" --project src/Aklena.Api
dotnet ef database update --project src/Aklena.Infrastructure --startup-project src/Aklena.Api
```

Then start the API:

```bash
dotnet run --project src/Aklena.Api --launch-profile http
```

Open <http://localhost:5095/health>. It should return `Healthy`.

Then, in a second terminal, start the web client and open <http://localhost:5173>:

```bash
cd client
npm install
npm run dev
```

The client calls `http://localhost:5095`. Set `VITE_API_URL` to use another address.

## Docs

[Requirements](docs/01-business-requirements.md) · [Design](docs/00-design.md) · [Decisions](docs/03-decisions.md) · [Checklist](docs/02-checklist.md) · [Work log](docs/04-worklog.md)

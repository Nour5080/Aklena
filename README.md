# Aklena

أكلنا

A web app that answers the daily household question: **"What do we eat today?"**

Aklena ranks a catalog of dishes for each user by taste and by how long ago they last ate each one. Instead of a checkout, the cart has a "we'll eat it" button that logs the meal. In party mode the household picks together in a shared cart, and the host makes the final call. It is a portfolio project and it is also used at home. It targets Egypt: Arabic (RTL) first, English second.

## Contents

- [Status](#status)
- [Features](#features)
- [How ranking works](#how-ranking-works)
- [Architecture](#architecture)
- [Tech](#tech)
- [Run locally](#run-locally)
- [Tests](#tests)
- [Configuration](#configuration)
- [API overview](#api-overview)
- [Repo layout](#repo-layout)
- [Docs](#docs)
- [License](#license)

## Status

| Phase | Status |
|---|---|
| 1. Foundation + catalog | Completed |
| 2. Taste and ranking | Completed |
| 3. Content and filters | Completed |
| 4. Party | Demo passed; a real party at home waits for Phase 5 |
| 5. Deployment (free hosting only) | In progress |

Details are in [docs/02-checklist.md](docs/02-checklist.md). Decision numbers like D-41 point to [docs/03-decisions.md](docs/03-decisions.md).

## Features

**Catalog**
- Import dishes by country from TheMealDB. They arrive as `PendingReview`; an admin translates and edits them, then marks them `Published` or `Rejected` (FR-03..05, D-33).
- 100+ home recipes, mostly Egyptian, are written in the code (`HomeDishes`, `MoreHomeDishes`), with open-license photo credits (D-70, D-71, D-88).
- A dish has Arabic and English names, steps, a YouTube video (https and YouTube hosts only, D-19), a photo, prep time, effort (Quick / Normal / Feast), meals (breakfast / lunch / dinner as a `[Flags]` enum, D-87) and ingredients.
- Arabic-normalized search: ة/ه, أ/إ/آ/ا, ى/ي, diacritics and case are ignored. It works on a stored normalized `SearchText` column (D-23).
- Users can add their own preparation methods. They show with the author's name after an admin approves them (D-52).

**Personal use**
- Personal ranking by taste and recency (D-41, D-42). See [How ranking works](#how-ranking-works).
- "Pick for me" draws one dish from a weighted group (D-85).
- Fridge filter: dishes ranked by the share of non-staple ingredients you have, with up to 3 missing ingredients shown (D-48, D-49, D-54, D-68). "Counts as" lets one ingredient stand in for a main one. The fridge is saved per account (D-82) and per browser tab for visitors (D-83).
- Time, effort and meal filters.
- Shopping list for the whole cart, missing items only (D-51).
- Cart: "we'll eat it" logs the meal to history, clears the cart, and offers a 30 second undo (D-20, D-44).

**Party** (D-56..D-62, D-77, D-80)
- The host shares a link with an unguessable 128-bit code. Guests join with a name only.
- Guests get a JWT with its own audience and no `sub` claim, so it can never open user endpoints (D-58).
- The shared cart shows live counts over the SignalR hub `/hubs/party`. The server sends a data-less `PartyChanged`, and each screen re-fetches (D-62).
- Only the host decides. The meal is logged for every registered participant.
- A party closes on a decision or after 3 hours of inactivity. This is checked on use, with no background job (D-61).
- The hub accepts only a 1-minute hub token in the query string (D-75).

**Security**
- ASP.NET Core Identity with JWT (HS256). The API refuses to start without a `Jwt:Key` of 32+ bytes (D-36).
- Tokens can be revoked: each request checks a hash of Identity's SecurityStamp. There is "log out of all devices". Admin tokens last 2 hours, user tokens 7 days (D-75).
- 5 wrong passwords for one account from one address block that address for 5 minutes; the owner still logs in from their own. The account itself locks only after 50 (D-73).
- Response time is similar with and without an account. Refused passwords are logged without the password or the typed email (D-79).
- Built-in rate limiter: auth 10/min per address, join 30/min per address, 300/min per person. Over the limit gives 429 with `Retry-After`. Request bodies are limited to 256 KB (D-72).
- Errors are always `ProblemDetails`.

**Concurrency** (D-65, D-74)
- An optimistic concurrency token on `Party`, with retry.
- A filtered unique index allows one open party per host.
- A row lock on the user serializes the cart and method limits.
- Race tests cover these: `tests/Aklena.Api.Tests/PartyRaceTests.cs` and `ConflictRetryTests.cs`.

## How ranking works

The rule lives in `src/Aklena.Domain/Taste/RankingCalculator.cs`:

```text
preference = 1.0
           + (liked ? 1.0 : 0)
           + min(0.1  * timesEaten, 0.5)
           + min(0.05 * interest,   0.25)

score = preference * recency
```

- `recency` rises linearly from 0 (just eaten) to 1 at the end of the user's cooldown. The cooldown defaults to 7 days and can be set from 1 to 60.
- A disliked dish always ranks last (`-1`).
- A dish the user has no data for scores `1.0`.

"Pick for me" (`PickCalculator.cs`) first draws a group: 50% dishes the fridge has at least half of, 30% liked dishes, 20% never tried. It then picks a dish inside that group, weighted by score squared. An empty group gives its share to the others. The random numbers are passed in, so the rule is unit-testable.

## Architecture

A light Clean Architecture. There is no MediatR, CQRS or repository layer over EF Core (D-10).

```mermaid
flowchart LR
    Client["React client"] --> Api["Api<br/>controllers, auth, rate limits, SignalR hub"]
    Api --> App["Application<br/>services, DTOs, interfaces"]
    Api --> Infra["Infrastructure<br/>EF Core + SQL Server, Identity/JWT, TheMealDB client"]
    App --> Domain["Domain<br/>entities, ranking, pick rules"]
    Infra -. implements interfaces of .-> App
    Infra --> DB[("SQL Server")]
    Infra --> MealDB["TheMealDB (external)"]
```

| Project | Responsibility | References |
|---|---|---|
| `src/Aklena.Domain` | Entities and business rules | nothing |
| `src/Aklena.Application` | Use cases, DTOs, interfaces | Domain |
| `src/Aklena.Infrastructure` | Database and external services | Application |
| `src/Aklena.Api` | HTTP endpoints | Application, Infrastructure |
| `client` | Web client (React) | calls the API |
| `tests/*` | Unit and integration tests | project under test |

## Tech

.NET 10 ASP.NET Core Web API · EF Core 10 + SQL Server · ASP.NET Core Identity + JWT · SignalR · xUnit · React 19 + TypeScript + Vite + React Router · @microsoft/signalr · oxlint

Data source: [TheMealDB](https://www.themealdb.com/).

## Run locally

Windows first.

**Prerequisites:** .NET 10 SDK or newer, SQL Server LocalDB (comes with Visual Studio or the SQL Server Express installer), Node.js 24 (the version used in development).

1. Restore the local tools (this installs `dotnet-ef` from `dotnet-tools.json`):

   ```powershell
   dotnet tool restore
   ```

2. Set the secrets. They live in user-secrets, never in the repo:

   ```powershell
   dotnet user-secrets set "Jwt:Key" "<random text, 32+ characters>" --project src/Aklena.Api
   dotnet user-secrets set "Admin:Email" "<admin email>" --project src/Aklena.Api
   dotnet user-secrets set "Admin:Password" "<8+ characters>" --project src/Aklena.Api
   ```

   The admin account is created at startup if it does not exist. An existing normal account with that email is never promoted.

3. Create the database:

   ```powershell
   dotnet ef database update --project src/Aklena.Infrastructure --startup-project src/Aklena.Api
   ```

   This creates `Aklena` on LocalDB. The dev connection string is in `appsettings.Development.json`. To use another SQL Server, leave that file alone and override the value on your machine:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:Default" "Server=<name>;Database=Aklena;Trusted_Connection=True;TrustServerCertificate=True" --project src/Aklena.Api
   ```

4. Start the API:

   ```powershell
   dotnet run --project src/Aklena.Api --launch-profile http
   ```

   Open <http://localhost:5095/health>. It should return `Healthy`.

5. In a second terminal, start the client and open <http://localhost:5173>:

   ```powershell
   cd client
   npm ci
   npm run dev
   ```

   The client calls `http://localhost:5095`. Set `VITE_API_URL` to use another address.

6. Add the first data. A new database has no dishes. Log in at `/login` with the admin account, then do one of these:
   - Import a country from TheMealDB at `/admin/import`.
   - Add the home recipes. Their button was removed from the UI (D-86), but the endpoint stays:

   ```powershell
   $login = Invoke-RestMethod -Method Post -Uri http://localhost:5095/api/auth/login -ContentType 'application/json' -Body (@{ email = '<admin email>'; password = '<admin password>' } | ConvertTo-Json)
   Invoke-RestMethod -Method Post -Uri http://localhost:5095/api/admin/imports/home-dishes -Headers @{ Authorization = "Bearer $($login.accessToken)" }
   ```

   Both ways add dishes as `PendingReview`. Publish them from `/admin/dishes` (publishing needs an Arabic name). Repeating the import is safe: nothing is added twice.

## Tests

```powershell
dotnet test
```

Run it from the repo root.

- `tests/Aklena.Domain.Tests`: unit tests for the business rules (ranking and others).
- `tests/Aklena.Api.Tests`: integration tests with `WebApplicationFactory` against a real SQL Server LocalDB database named `Aklena_Tests`. It is dropped and recreated on each run (D-25). The factory refuses to run against any other database name, so the tests never touch the dev database. They need LocalDB `(localdb)\MSSQLLocalDB` specifically.

Client checks, from `client/`:

```powershell
npm run build
npm run lint
```

## Configuration

| Key | Where | Notes |
|---|---|---|
| `Jwt:Key` | user-secrets | Required, 32+ bytes |
| `Admin:Email`, `Admin:Password` | user-secrets | First admin account |
| `ConnectionStrings:Default` | `appsettings.Development.json` | LocalDB by default |
| `AllowedHosts` | `appsettings.json` | Names the API answers to; this computer only by default. On a host, set its real name, or every request gets a 400 |
| `Cors:Origins` | `appsettings.Development.json` | `http://localhost:5173` |
| `RateLimits:AuthPerMinute`, `JoinPerMinute`, `PerMinute` | code defaults (`RateLimitOptions`), override in any settings source | 10 / 30 / 300 |
| `MealDb:BaseUrl` | `appsettings.json` | TheMealDB address |
| `VITE_API_URL` | client env | Default `http://localhost:5095`. The build also writes it into `_headers`: the page may call no other address |

## API overview

Access levels: **Public**, **User**, **Party member** (a user token or a guest token), **Admin**.

| Group | Routes | Access |
|---|---|---|
| Auth (rate limited) | `POST api/auth/register`, `POST api/auth/login` (returns `accessToken`, `expiresAtUtc`) | Public |
| | `POST api/auth/change-password`, `POST api/auth/logout-everywhere`, `POST api/auth/renew` (a new token for a user, D-103) | User |
| Catalog | `GET api/dishes` (query: `region`, `cuisineId`, `search`, `maxMinutes`, `effort`, `meal`, `have`, `page`, `pageSize`; ranked for a logged-in user) | Public |
| | `GET api/dishes/{id}`, `GET api/cuisines` (`?onlyWithDishes=true`), `GET api/ingredients`, `GET api/dishes/{dishId}/methods` | Public |
| Taste | `GET api/dishes/pick`, `PUT` / `DELETE api/dishes/{dishId}/reaction` | User |
| Cart | `GET api/cart`, `GET api/cart/shopping-list`, `PUT` / `DELETE api/cart/{dishId}`, `POST api/cart/{dishId}/eat` | User |
| Meals | `GET api/meals` (history), `POST api/meals/{id}/undo` | User |
| Me | `GET` / `PUT api/me/settings` | User |
| | `GET api/me/fridge`, `PUT` / `DELETE api/me/fridge/{ingredientId}`, `DELETE api/me/fridge` | User |
| Methods | `POST api/dishes/{dishId}/methods`, `DELETE api/methods/{id}` | User |
| Party | `POST api/parties` (create) | User |
| | `GET api/parties/{code}/preview` | Public |
| | `POST api/parties/{code}/join` (guest gives a name, rate limited) | Public |
| | `GET api/parties/{code}`, `PUT` / `DELETE api/parties/{code}/cart/{dishId}`, `POST api/parties/{code}/decide`, `POST api/parties/{code}/end`, `DELETE api/parties/{code}/participants/{participantId}`, `POST api/parties/hub-token` | Party member |
| | SignalR hub `/hubs/party` | Party member (hub token) |
| Admin: dishes | `GET`, `GET {id}`, `POST`, `PUT {id}`, `GET` / `PUT {id}/ingredients`, `POST {id}/publish`, `POST {id}/reject`, `POST {id}/return-to-review` under `api/admin/dishes` | Admin |
| Admin: imports | `POST api/admin/imports/themealdb` (body `{"area":"Egypt"}`), `POST .../ingredients`, `POST .../home-dishes` | Admin |
| Admin: ingredients | `GET`, `GET {id}`, `POST`, `PUT {id}`, `POST known` under `api/admin/ingredients` | Admin |
| Admin: methods | `GET`, `POST {id}/publish`, `POST {id}/reject` under `api/admin/methods` | Admin |
| Health | `GET /health` returns `Healthy` | Public |

## Repo layout

```text
src/
  Aklena.Domain/           entities, ranking and pick rules
  Aklena.Application/      services, DTOs, interfaces, built-in recipes
  Aklena.Infrastructure/   EF Core, migrations, Identity/JWT, TheMealDB client
  Aklena.Api/              controllers, auth, rate limits, SignalR hub
tests/
  Aklena.Domain.Tests/     unit tests
  Aklena.Api.Tests/        integration tests (LocalDB)
client/src/
  pages/                   screens
  components/              shared UI
  api/                     API client and types
  auth/                    login session and route guards
docs/                      requirements, design, decisions, checklist, work log
```

## Docs

- [Requirements](docs/01-business-requirements.md)
- [Design](docs/00-design.md)
- [Decision log](docs/03-decisions.md)
- [Checklist](docs/02-checklist.md)
- [Work log](docs/04-worklog.md)
- [Fridge improvements](docs/05-fridge-improvements.md)

Way of working: each decision is logged before it is built, and tests come first where the checklist names them.

## License

MIT. See [LICENSE](LICENSE). Copyright 2026 Nour Mohamed.

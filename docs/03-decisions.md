# Aklena — Decision Log

> **Rules:**
> - An Approved decision changes only with Nour's explicit approval. If you think one is wrong, propose the alternative with trade-offs; Nour decides.
> - Add every new decision here (next number) **before** implementing it.
> - Decisions belong to this project only. Never mix with Nour's other projects.
>
> Status: Approved / Needs Decision / Superseded. "Source": *Nour* = his choice; *Proposed* = suggested during design/plan review, approved by Nour.

| # | Date | Decision | Source | Status | Why / rejected alternatives |
|---|---|---|---|---|---|
| D-01 | 2026-12-07 | Purpose: portfolio + home use; may open to public later | Nour | Approved | — |
| D-02 | 2026-12-07 | Scale-ready design, no scale build now | Nour | Approved | microservices/caching day one = overengineering |
| D-03 | 2026-12-07 | Hybrid catalog: TheMealDB + Nour's review + admin additions | Nour | Approved | API only (little Egyptian food) / manual only (slow) |
| D-04 | 2026-12-07 | User preparation methods shown with author name, after admin approval | Nour | Approved | instant publish (spam risk); later: report + trusted users |
| D-05 | 2026-12-07 | Eaten dish drops then rises gradually; cooldown user-adjustable | Nour | Approved | staying on top = same 5 dishes forever |
| D-06 | 2026-12-07 | Web first; API client-agnostic | Nour | Approved | Flutter: guests must install, recruiters can't try easily |
| D-07 | 2026-12-07 | Frontend React | Nour | Approved | Blazor |
| D-08 | 2026-12-07 | Party guests: link + name, no account, no history | Nour | Approved | mandatory account / guest→account (later) |
| D-09 | 2026-12-07 | Egypt only; AR + EN only; two columns per text (`XxxAr`/`XxxEn`); UI Arabic first | Nour | Approved | translations table (unneeded for 2 fixed languages) |
| D-10 | 2026-12-07 | Light Clean Architecture (Domain/Application/Infrastructure/Api); no MediatR/CQRS/repository over EF | Nour | Approved | layered monolith / modular monolith / microservices |
| D-11 | 2026-12-07 | Like/dislike buttons; cart + "we'll eat it" records history | Nour | Approved | 3-level rating / next-day prompt |
| D-12 | 2026-12-11 | ASP.NET Core Web API + EF Core + SQL Server + SignalR | Nour | Approved | — |
| D-13 | 2026-12-11 | Auth: ASP.NET Core Identity + JWT; guest gets temporary party-scoped token | Proposed | Approved | — |
| D-14 | 2026-12-11 | Ranking `preference × recencyFactor`; unknown dish = neutral | Proposed | Approved | weights tuned in phase 2 |
| D-15 | 2026-12-11 | "Pick for me" = random among top 5 | Proposed | Approved | — |
| D-16 | 2026-12-11 | Ingredients in own table (`NameAr`/`NameEn`) | Proposed | Approved | — |
| D-17 | 2026-12-11 | Shopping list shows only missing items when user entered what they have | Proposed | Approved | — |
| D-18 | 2026-12-11 | Party closes on decision or after 3 h inactivity | Proposed | Approved | — |
| D-19 | 2026-12-11 | Video URLs: https + YouTube hosts only | Proposed | Approved | — |
| D-20 | 2026-12-11 | Cart clears after "we'll eat it"; 30 s undo | Proposed | Approved | — |
| D-21 | 2026-12-11 | Party = shared cart (same domain model) | Proposed | Approved | separate voting model (duplicate code) |
| D-22 | 2026-12-11 | Cuisine = country, belongs to Region; filter by both | Proposed | Approved | TheMealDB groups by country; Nour wants "Asian" |
| D-23 | 2026-12-11 | Stored normalized `SearchText` for Arabic search | Proposed | Approved | plain `LIKE` fails on "مكرونه" vs "مكرونة" |
| D-24 | 2026-12-11 | Validation: DataAnnotations on request DTOs + `[ApiController]` auto-400 | Proposed | Approved | FluentValidation (extra library) |
| D-25 | 2026-12-11 | Tests: xUnit + `WebApplicationFactory`; separate test DB `Aklena_Tests` on LocalDB, dropped and recreated on each test run (approved by Nour once; never touches the dev DB) | Proposed | Approved | SQLite (differs from SQL Server) / Testcontainers (needs Docker) |
| D-26 | 2026-12-11 | Phase 1 images: `ImageUrl` only; upload later | Proposed | Approved | upload now (storage work) |
| D-27 | 2026-12-11 | Project name **Aklena** (أكلنا); namespaces `Aklena.*` | Nour | Approved | — |
| D-28 | 2026-12-11 | .NET 10 | Nour | Approved | — |
| D-29 | 2026-12-11 | React with TypeScript (Vite) | Nour | Approved | JavaScript |
| D-30 | 2026-12-11 | Work goes task by task; Nour reviews every task with full details before it is committed | Nour | Approved | — |
| D-31 | 2026-12-11 | Repo docs and code in English | Nour | Approved | — |
| D-32 | 2026-12-11 | **Git:** each commit fully prepared (files + message + exact commands); Nour runs commit/push himself. **No co-author or generated-by trailers in the repo or commit messages.** | Nour | Approved | — |
| D-33 | 2026-12-11 | Dish lifecycle after reject: `Reject()` also hides a published dish, and a `Rejected` dish can go back to `PendingReview` with a "return to review" action | Proposed | Implemented in Task 1.8; Nour to confirm | re-import skips a rejected dish because its `ExternalId` exists, so a mistaken reject would be permanent; the alternative was to keep reject final (simpler) |
| D-34 | 2026-12-11 | `Cuisine.MealDbArea` stores TheMealDB's **country name** (`India`), not the demonym (`Indian`) | Proposed | Approved | checked live: `filter.php?a=` with demonyms finds 472 of ~793 meals (none for India, France, United States) and 3 demonyms are shared by two countries; country names find all meals and are unique |
| D-35 | 2026-12-11 | Regions: Egypt is `MiddleEastern`; Morocco, Algeria, Tunisia, Libya and Sudan are `African` | Proposed | Approved | geography vs food: the alternative is to put these five under `MiddleEastern` with Egypt |
| D-36 | 2026-12-11 | Auth details: email is the username and unique; password 8–128 characters with no symbol rules; 5 wrong passwords lock the account for 5 minutes; register always gives the `User` role; roles are created by a migration; HS256 tokens; the API refuses to start without a 32+ byte `Jwt:Key`; an existing normal account with the admin email is never promoted | Proposed | Approved | Identity's default password rules (6 characters + symbol, digit, upper case) are harder to remember and allow shorter passwords |
| D-37 | 2026-12-11 | `GET /api/cuisines` has an optional `onlyWithDishes=true`, used by the browse filter; without it, all cuisines are returned (the admin needs them) | Proposed | Implemented in Task 1.9; Nour to confirm | only about 63 of 195 countries have meals, so a full list would be mostly empty choices |
| D-38 | 2026-12-12 | In Development the API does not redirect http to https; Production keeps `UseHttpsRedirection` | Proposed | Implemented in review fixes; Nour to confirm | the web client calls `http://localhost:5095`; with the `https` launch profile the redirect broke every CORS preflight. Alternatives: point the client at the https address (needs a trusted dev certificate), or a Vite proxy (removes CORS in dev, but production still needs it) |
| D-39 | 2026-12-12 | Paging: a `page` past the end returns the last page (the response's `page` says which) | Proposed | Implemented in review fixes; Nour to confirm | an old link to page 5 of 4 showed "no dishes" with no way back; the alternative was an empty page plus a "first page" link in the client |
| D-40 | 2026-12-12 | Two imports of the same country at once: the one that saves second returns 409 `ProblemDetails` (new `ConflictException`) and saves nothing; the admin imports again to add the rest | Proposed | Implemented in review fixes; Nour to confirm | before, it was a 500. Alternative: retry the save once automatically (more code for a rare admin-only case) |

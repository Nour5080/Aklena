# Aklena — Plan Checklist (4 phases)

**Goal:** web app answering "what do we eat today?" with a per-user ranked catalog, cart, and party mode.
**Architecture:** light Clean Architecture: `Domain` (entities + ranking) ← `Application` (use cases, DTOs, interfaces) ← `Infrastructure` (EF Core, TheMealDB, SignalR) ← `Api`. Separate React client.
**Stack:** .NET 10 ASP.NET Core Web API · EF Core + SQL Server (LocalDB in dev) · Identity + JWT · SignalR · xUnit · React + TypeScript + Vite.
**Spec:** `00-design.md`, `01-business-requirements.md`, `03-decisions.md`.

## Working rules
1. **One phase at a time.** Next phase starts only after Nour explicitly approves the previous one.
2. **Database:** creating a migration is allowed. **Applying it (`database update`), changing schema/data, or any destructive DB operation requires Nour's approval first.** Exception: the test DB `Aklena_Tests` (D-25).
3. **Git (D-32):** prepare each commit (files + message + exact commands). **Nour runs commit and push.** No co-author or generated-by trailers.
4. Read existing code first; never invent files or methods.
5. New decision → add to `03-decisions.md` before implementing. Never change an Approved decision without Nour.
6. Nothing is `Completed` before its tests pass (Nour runs them locally and reports output).
7. End of every session: update `04-worklog.md` and checkboxes here.
8. Status labels: **Completed / In Progress / Pending / Blocked / Needs Decision / Approved**.

## Phase status
| Phase | Status |
|---|---|
| 1. Foundation + catalog | **Needs Decision** (Task 1.12: demo + Phase 2 approval) |
| 2. Taste & ranking | Pending |
| 3. Content & filters | Pending |
| 4. Party | Pending |

## Global constraints
- AR + EN only: `XxxAr` / `XxxEn` for catalog text (D-09).
- Users see dishes only when `Status == Published`; publishing requires `NameAr` (FR-04).
- Video URL: `https` + host in {`youtube.com`, `www.youtube.com`, `m.youtube.com`, `youtu.be`} (D-19).
- All errors as `ProblemDetails`; never return entities.
- Roles: `Admin`, `User`.
- Paging: `page` starts at 1; `pageSize` default 20, max 50 (larger values clamped); a page past the end returns the last page (D-39).
- Secrets (JWT key, admin password, connection strings with credentials) only in user-secrets, never committed.

## Review focus (cases the spec implies but could bite users)
1. Arabic search with variant spelling ("مكرونه" vs "مكرونة") must match → Task 1.9 `Search_IgnoresTaMarbutaAndHamza`
2. Importing the same area twice → no duplicates → Task 1.7 `Import_SameAreaTwice_SkipsExisting`
3. TheMealDB down/slow → 502 with clear message, nothing partial saved → Task 1.7 `Import_WhenUpstreamFails_Returns502`
4. Non-YouTube or `javascript:` video link → 400 → Tasks 1.2, 1.8
5. Normal user calling admin endpoint / requesting a pending dish by id → 403 / 404 → Tasks 1.8, 1.9

---

# Phase 1: Foundation + catalog — In Progress

**Objective:** user browses real dishes in Arabic and filters them; Nour imports, reviews, publishes.
**Scope:** solution, catalog domain, DB, auth, TheMealDB import, admin review, public browse/filter/search, React (browse + admin).
**Dependencies:** SQL Server LocalDB + .NET 10 SDK + Node on Nour's machine; Nour's approval to apply the first migration.
**Deliverables:** API with passing tests; React showing published dishes; admin review page.
**Completion criteria:** all tests pass on Nour's machine; Task 1.12 manual checklist done; Nour saw a demo and approved.

### File structure
```
Aklena.sln
src/Aklena.Domain/          Catalog/{Dish, Cuisine, Region, DishStatus, DishSource, Effort}.cs
                            Common/{ArabicNormalizer, VideoUrl, DomainException}.cs
src/Aklena.Application/     Catalog/{CatalogQueries, DishAdminService, ImportService}.cs, Catalog/Dtos/*.cs
                            Abstractions/{IAppDbContext, IMealSource}.cs, Common/{NotFoundException, UpstreamUnavailableException, PagedResult}.cs
src/Aklena.Infrastructure/  Persistence/{AppDbContext, CuisineSeed}.cs, Persistence/Configurations/*.cs, Persistence/Migrations/
                            Identity/{AppUser, JwtTokenService, AdminSeeder}.cs
                            MealDb/{TheMealDbClient, MealDbModels}.cs
src/Aklena.Api/             Controllers/{Auth, Dishes, Cuisines, AdminDishes, AdminImports}Controller.cs
                            ErrorHandling/ProblemDetailsExceptionHandler.cs, Program.cs
tests/Aklena.Domain.Tests/
tests/Aklena.Api.Tests/     (integration: WebApplicationFactory, DB Aklena_Tests)
client/                     (React + TS + Vite)
```

### Task 1.1: Solution & projects — Completed
**Produces:** `GET /health` → 200.
- [x] `.gitignore` (dotnet + node), `README.md` (short). Nour runs `git init`; remote: `github.com/Nour5080/Aklena`.
- [x] 4 src projects + 2 test projects on `net10.0`. References one direction only: `Api → Application, Infrastructure`; `Infrastructure → Application`; `Application → Domain`; `Domain` → nothing.
- [x] Failing test `Health_Returns200` → `app.MapHealthChecks("/health")` → passes.
- [x] Commit (prepared): `chore: scaffold solution`

### Task 1.2: Catalog domain — Completed
**Produces:**
- `enum DishStatus { PendingReview, Published, Rejected }`, `enum DishSource { Admin, TheMealDb }`, `enum Effort { Quick, Normal, Feast }`
- `enum Region { MiddleEastern, Asian, European, African, American, LatinAmerican, Other }`
- `class Cuisine { int Id; string NameAr; string NameEn; Region Region; string? MealDbArea }`
- `class Dish { Guid Id; string? NameAr; string NameEn; string? DescriptionAr; string? DescriptionEn; string? InstructionsAr; string? InstructionsEn; int CuisineId; string? VideoUrl; string? ImageUrl; int? PrepMinutes; Effort? Effort; DishStatus Status; DishSource Source; string? ExternalId; string SearchText; DateTime CreatedAtUtc; DateTime? PublishedAtUtc }`
  - `void Publish(DateTime nowUtc)` — throws `DomainException("NameAr is required to publish.")` if `NameAr` blank; throws `DomainException` if status ≠ `PendingReview`.
  - `void Reject()`; `void SetVideoUrl(string? url)` (uses `VideoUrl.IsValid`, throws `DomainException` if invalid); `void RefreshSearchText()` = `Normalize(NameAr) + " " + Normalize(NameEn)`.
- `static class ArabicNormalizer { string Normalize(string? s) }` — remove diacritics (U+064B–U+0652) and tatweel (U+0640); `أإآ→ا`; `ة→ه`; `ى→ي`; lowercase; collapse whitespace; trim.
- `static class VideoUrl { bool IsValid(string? url) }`
- [x] Failing tests (`Aklena.Domain.Tests`):
  - `Publish_WithoutNameAr_Throws`, `Publish_FromPending_SetsStatusAndDate`, `Publish_WhenAlreadyPublished_Throws`
  - `VideoUrl_AcceptsYoutubeHosts` (4 hosts), `VideoUrl_Rejects` (`"http://youtube.com/x"`, `"https://evil.com"`, `"javascript:alert(1)"`, `"https://youtube.com.evil.com"`)
  - `Normalize("مَكرونة") == "مكرونه"`, `Normalize("إبراهيم") == "ابراهيم"`, `Normalize("  Béchamel  Pasta ") == "béchamel pasta"`
- [x] Implement → pass → Commit: `feat(domain): catalog entities and rules`

### Task 1.3: Database — Completed
**Produces:** `AppDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>, IAppDbContext` with `DbSet<Dish> Dishes`, `DbSet<Cuisine> Cuisines`.
- [x] Configurations: `NameAr`/`NameEn` max 200; `SearchText` max 500 + index; **unique filtered index on `ExternalId` (not null)**; enums stored as strings.
- [x] `CuisineSeed` via `HasData`: all TheMealDB areas with Arabic name + region. **Verify the list against `list.php?a=list` before writing.**
- [x] `dotnet ef migrations add InitialCatalog` → **STOP: ask Nour before `database update`.** Applied by Nour on 2026-12-11.
- [x] Test `DbContext_CanSaveAndLoadDish` (on `Aklena_Tests`) → Commit: `feat(infra): db context, seed, initial migration`

### Task 1.4: Auth — Completed
**Produces:**
- `POST /api/auth/register {email, password, displayName}` → 201 `{userId}` · 409 duplicate email · 400 invalid
- `POST /api/auth/login {email, password}` → 200 `{accessToken, expiresAtUtc}` · 401
- JWT claims `sub`, `role`; lifetime 7 days; key from user-secrets.
- `AdminSeeder`: creates admin from `Admin:Email` / `Admin:Password` (user-secrets) if missing.
- [x] Tests: `Register_Returns201`, `Register_DuplicateEmail_Returns409`, `Login_WrongPassword_Returns401`, `Login_ReturnsTokenWithRole`
- [x] Commit: `feat(auth): identity and jwt`

### Task 1.5: Errors & validation — Completed
**Produces:** `IExceptionHandler` mapping `DomainException`→400, `NotFoundException`→404, `UpstreamUnavailableException`→502, anything else→500 without stack trace; all ProblemDetails.
- [x] Tests: `DomainException_MapsTo400ProblemDetails`, `Unhandled_MapsTo500WithoutDetails`
- [x] Commit: `feat(api): problem details error handling`

### Task 1.6: TheMealDB client — Completed
**Produces:** `interface IMealSource { Task<IReadOnlyList<string>> GetMealIdsByAreaAsync(string area, CancellationToken ct); Task<MealDto?> GetMealAsync(string id, CancellationToken ct); }`
`record MealDto(string Id, string Name, string Area, string? Instructions, string? ImageUrl, string? YoutubeUrl)`
- `area` is the country name (D-34); `MealDto.Area` is read from `strCountry`, because `strArea` is often null.
- Base URL `https://www.themealdb.com/api/json/v1/1/` from config; timeout 10 s; network error / 5xx → `UpstreamUnavailableException`; `"meals": null` → empty list / null (not an exception).
- [x] Tests with fake `HttpMessageHandler`: `GetMealIds_ParsesList`, `GetMealIds_NullMeals_ReturnsEmpty`, `GetMeal_MapsFields`, `ServerError_ThrowsUpstreamUnavailable`
- [x] Commit: `feat(infra): themealdb client`

### Task 1.7: Import — Completed
**Produces:** `POST /api/admin/imports/themealdb {area}` [Admin] → 200 `ImportResultDto(int Imported, int Skipped, int Failed, IReadOnlyList<string> Errors)`
- Area must match a `Cuisine.MealDbArea`, else 400.
- Per meal: `ExternalId` exists → skipped; else new `Dish` (`PendingReview`, `Source=TheMealDb`, `NameEn`, `InstructionsEn`, `ImageUrl`, `VideoUrl` if valid else null).
- `GetMealIdsByAreaAsync` fails → 502, nothing saved. One meal fails → `Failed++`, rest continue.
- [x] Tests (fake `IMealSource`): `Import_CreatesPendingDishes`, `Import_SameAreaTwice_SkipsExisting`, `Import_WhenUpstreamFails_Returns502`, `Import_UnknownArea_Returns400`, `Import_AsUser_Returns403`
- [x] Commit: `feat(catalog): themealdb import`

### Task 1.8: Admin review — Completed
**Produces** (all [Admin]):
- `GET /api/admin/dishes?status=PendingReview&page&pageSize` → `PagedResult<AdminDishDto>`
- `GET /api/admin/dishes/{id}` → `AdminDishDto` / 404
- `POST /api/admin/dishes` (`UpsertDishRequest`) → 201; `Source=Admin`, published immediately (`NameAr` required)
- `PUT /api/admin/dishes/{id}` → 204
- `POST /api/admin/dishes/{id}/publish` → 204 / 400 if `NameAr` missing
- `POST /api/admin/dishes/{id}/reject` → 204
- `POST /api/admin/dishes/{id}/return-to-review` → 204 / 400 if not rejected (D-33)
- `UpsertDishRequest`: `NameAr` (max 200), `NameEn` (required, max 200), descriptions/instructions (max 8000), `CuisineId`, `VideoUrl`, `ImageUrl`, `PrepMinutes` (1–1440), `Effort`.
- [x] Tests (`Publish_ThenVisibleInPublicList` is in Task 1.9, where the public list exists): `Publish_WithoutNameAr_Returns400`, `Publish_ThenVisibleInPublicList`, `Create_InvalidVideoUrl_Returns400`, `AdminEndpoints_AsUser_Return403`, `AdminEndpoints_Anonymous_Return401`
- [x] Commit: `feat(catalog): admin review`

### Task 1.9: Public browse — Completed
**Produces** (anonymous allowed):
- `GET /api/cuisines?onlyWithDishes` (D-37) → `CuisineDto(int Id, string NameAr, string NameEn, string Region)[]`
- `GET /api/dishes?region&cuisineId&search&page&pageSize` → `PagedResult<DishSummaryDto(Guid Id, string NameAr, string NameEn, string CuisineNameAr, string? ImageUrl, int? PrepMinutes, string? Effort)>`; ordered by `NameAr` (personal ranking in phase 2).
- `GET /api/dishes/{id}` → `DishDetailsDto` / **404 if not Published**.
- `search` normalized with `ArabicNormalizer.Normalize`, matched against `SearchText`.
- [x] Tests: `List_OnlyPublished`, `Filter_ByRegion_Asian`, `Search_IgnoresTaMarbutaAndHamza`, `Search_English_CaseInsensitive`, `Details_PendingDish_Returns404`, `PageSize_Over50_Clamped`
- [x] Commit: `feat(catalog): public browse`

### Task 1.10: React — browse — Completed
**Files:** `client/` (Vite + TS), `src/api/client.ts`, `src/pages/{Login,Register,Browse,DishDetails}.tsx`
- [x] `<html dir="rtl" lang="ar">`; API CORS allows dev origin only (from config).
- [x] Browse: cards, region + country filter, search box, paging.
- [x] Dish details: names, cuisine, instructions, time, YouTube embed via `youtube-nocookie.com`.
- [x] Login/Register; token in `localStorage` (accepted for now; trade-off noted in worklog).
- [x] Manual check on real dishes → Commit: `feat(client): browse and auth pages`

### Task 1.11: React — admin — Completed
**Files:** `src/pages/admin/{Import,DishList,EditDish}.tsx`; role-guarded routes.
- [x] Import page: pick area → result.
- [x] Dish list by status → edit (Arabic name, prep minutes, effort) → publish/reject/return to review; add a new dish.
- [x] Manual check → Commit: `feat(client): admin review pages`

### Task 1.12: Phase close — Needs Decision
- [x] `dotnet test` all green; `npm run build` clean.
- [x] Manual (how it was done: worklog): import Egyptian → review 3 dishes → publish → visible in browse → Arabic search finds them.
- [x] Code review of Tasks 1.5–1.12 (2026-12-12): 1 important + 4 minor findings, all fixed (`Import_WhenAnotherImportSavesFirst_Returns409`, `ConflictException_MapsTo409ProblemDetails`, `Development_DoesNotRedirectToHttps`, `Page_PastTheEnd_ReturnsLastPage`, `Page_WhenNothingMatches_IsOne`).
- [ ] Update `04-worklog.md` + checkboxes → **demo to Nour → wait for Phase 2 approval.**

---

# Phase 2: Taste & ranking — Pending
**Objective:** personal ranking. **Depends on:** Phase 1 approved. **Done when:** ranking edge-case tests pass, cart works end-to-end, demo approved.
> Signatures and test names are detailed at phase start (Phase 1 may change things).
- [ ] Entities: `DishReaction(UserId, DishId, bool Liked)`, `CartItem(UserId, DishId, AddedAtUtc)`, `MealLog(UserId, DishId, EatenAtUtc, Source: Cart|Party)`, `UserSettings(CooldownDays = 7)`
- [ ] `RankingCalculator` (Domain) + tests: eaten today ≈ 0; after cooldown = 1; unknown = neutral; disliked at bottom.
- [ ] Endpoints: like/dislike/clear; cart add/remove/list; `POST /api/cart/{dishId}/eat`; 30 s undo; history.
- [ ] `GET /api/dishes` for logged-in user ordered by ranking.
- [ ] `GET /api/dishes/pick` — random among top 5.
- [ ] Settings: update `CooldownDays`.
- [ ] React: buttons, cart page + "we'll eat it", history, pick-for-me, settings.

# Phase 3: Content & filters — Pending
**Objective:** smarter browsing + user content. **Depends on:** Phase 2 approved.
- [ ] `Ingredient(NameAr, NameEn)` + `DishIngredient(Quantity text)`; re-fetch TheMealDB ingredients via `ExternalId`; translate in review.
- [ ] Fridge filter ranked by % available.
- [ ] Time/effort filter.
- [ ] Shopping list (all / missing only).
- [ ] `DishVariant(UserId, DishId, Title, Instructions, Status)` + admin approval + shown under "other preparation methods" with author name.
- [ ] React for all of the above.

# Phase 4: Party — Pending
**Objective:** household decides together. **Depends on:** Phase 3 approved.
- [ ] `Party(HostUserId, Code, Status, LastActivityUtc)` + `PartyParticipant(UserId? | GuestName)` + shared cart (reuse cart logic, D-21).
- [ ] Temporary guest token scoped to its party (tests for isolation).
- [ ] SignalR hub: join, add/remove, live counts.
- [ ] Host-only "we'll eat it" → `MealLog` per registered participant + interest signal.
- [ ] Auto-close after 3 h inactivity (simple background job).
- [ ] React: create party, share link, guest page, live shared cart.
- [ ] Portfolio deployment (new decision needed).

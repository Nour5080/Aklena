# Aklena — Plan Checklist (4 phases)

**Goal:** web app answering "what do we eat today?" with a per-user ranked catalog, cart, and party mode.
**Architecture:** light Clean Architecture: `Domain` (entities + ranking) ← `Application` (use cases, DTOs, interfaces) ← `Infrastructure` (EF Core, TheMealDB, SignalR) ← `Api`. Separate React client.
**Stack:** .NET 10 ASP.NET Core Web API · EF Core + SQL Server (LocalDB in dev) · Identity + JWT · SignalR · xUnit · React + TypeScript + Vite.
**Spec:** `00-design.md`, `01-business-requirements.md`, `03-decisions.md`.

## Working rules
1. **One phase at a time.** Next phase starts only after Nour explicitly approves the previous one.
2. **Database:** creating a migration is allowed; since D-55 (2026-12-12) dev-DB migrations are applied during the task. **Any destructive DB operation still requires Nour's approval first.** The test DB `Aklena_Tests` is free to use (D-25).
3. **Git (D-32, D-55):** each task ends with a commit (explicit files, no co-author or generated-by trailers). **Nour pushes.** No pull, merge, rebase, reset or force.
4. Read existing code first; never invent files or methods.
5. New decision → add to `03-decisions.md` before implementing. Never change an Approved decision without Nour.
6. Nothing is `Completed` before its tests pass (Nour runs them locally and reports output).
7. End of every session: update `04-worklog.md` and checkboxes here.
8. Status labels: **Completed / In Progress / Pending / Blocked / Needs Decision / Approved**.

## Phase status
| Phase | Status |
|---|---|
| 1. Foundation + catalog | **Completed** (approved by Nour 2026-12-12) |
| 2. Taste & ranking | **Completed** |
| 3. Content & filters | **Completed** |
| 4. Party | **In Progress** (demo passed 2026-12-22; a real party at home, on phones, waits for the addresses of Phase 5) |
| 5. Deployment | **In Progress** (started by Nour 2026-12-22). Trial of MonsterASP.NET + Cloudflare Pages (D-106) |
| 6. Android app | **In Progress** (started 2026-12-22, before Phase 5: D-104). Tasks 6.1 to 6.12 Completed; 6.13 In Progress: the first signed APK is made; the second copy of the key, the share sheet and the party links are open |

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

# Phase 1: Foundation + catalog — Completed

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

### Task 1.12: Phase close — Completed
- [x] `dotnet test` all green; `npm run build` clean.
- [x] Manual (how it was done: worklog): import Egyptian → review 3 dishes → publish → visible in browse → Arabic search finds them.
- [x] Code review of Tasks 1.5–1.12 (2026-12-12): 1 important + 4 minor findings, all fixed (`Import_WhenAnotherImportSavesFirst_Returns409`, `ConflictException_MapsTo409ProblemDetails`, `Development_DoesNotRedirectToHttps`, `Page_PastTheEnd_ReturnsLastPage`, `Page_WhenNothingMatches_IsOne`).
- [x] Update `04-worklog.md` + checkboxes → demo to Nour (2026-12-12, on `Aklena_Tests`) → Phase 2 approved.

---

# Phase 2: Taste & ranking — Completed

**Objective:** every logged-in user gets their own ranked list; cart + "we'll eat it" + history close the loop.
**Scope:** taste entities, ranking, reactions, cart, eat + undo, history, settings, ranked browse, pick-for-me, React for all of it.
**Dependencies:** Phase 1 (done); D-41..D-45 (approved); Nour's approval to apply the `TasteAndCart` migration to the dev DB.
**Deliverables:** API with passing tests; React pages for cart, history, settings; buttons on dish pages.
**Completion criteria:** all tests pass on Nour's machine; Task 2.7 manual checklist done; demo approved.

### Review focus (Phase 2)
1. An eaten dish drops to the bottom, then climbs back over the cooldown → Task 2.1 `RecencyFactor_HalfwayThroughCooldown_IsHalf`, Task 2.5 `List_LoggedIn_EatenTodayDropsToBottom`
2. Forgotten / unknown dishes beat a liked dish eaten yesterday (anti-goal: same 5 on top) → Task 2.1 `Score_LikedDishEatenYesterday_RanksBelowUnknown`
3. Undo after 30 s is refused by the **server** clock, not the client → Task 2.4 `Undo_After30Seconds_Returns400`
4. A user never sees or changes another user's cart, history or reactions → Task 2.4 `Cart_IsPerUser`, `Undo_OtherUsersMeal_Returns404`
5. A dish rejected after being liked or put in a cart disappears from the cart and the list, without errors → Task 2.4 `Cart_HidesDishThatIsNoLongerPublished`

### File structure (new)
```
src/Aklena.Domain/        Taste/{DishReaction, CartItem, MealLog, MealLogSource, DishInterest, UserSettings, DishSignals, RankingCalculator}.cs
src/Aklena.Application/   Taste/{ReactionService, CartService, MealService, SettingsService}.cs, Taste/Dtos/*.cs
                          Catalog/CatalogQueries.cs (ranked list, pick, "me" on details)
                          Abstractions/IAppDbContext.cs (+5 DbSets)
src/Aklena.Infrastructure/Persistence/Configurations/{DishReaction, CartItem, MealLog, DishInterest, UserSettings}Configuration.cs
                          Persistence/Migrations/*_TasteAndCart.cs
src/Aklena.Api/           Controllers/{Reactions, Cart, Meals, Settings}Controller.cs, Auth/CurrentUser.cs (user id from `sub`)
tests/Aklena.Domain.Tests/Taste/RankingCalculatorTests.cs
tests/Aklena.Api.Tests/   {Reaction, Settings, Cart, Meal, RankedCatalog}Tests.cs, Infrastructure/TestClock.cs
client/src/pages/         {Cart, History, Settings}.tsx; DishDetails (buttons), Browse (pick-for-me)
```

### Task 2.1: Ranking (Domain) — Completed
**Produces** (pure code, no database):
- `record DishSignals(bool? Liked, int TimesEaten, int InterestCount, DateTime? LastEatenAtUtc)`
- `static class RankingCalculator` (weights: D-41)
  - `double Preference(bool? liked, int timesEaten, int interestCount)` = `(liked == true ? 2.0 : 1.0) + Math.Min(0.1 * timesEaten, 0.5) + Math.Min(0.05 * interestCount, 0.25)` → 1.0 (unknown) … 2.75 (max)
  - `double RecencyFactor(DateTime? lastEatenAtUtc, DateTime nowUtc, int cooldownDays)` — 1.0 if never eaten; linear 0 → 1 over the cooldown; a future date counts as "just now"; `cooldownDays < 1` throws `ArgumentOutOfRangeException`
  - `double Score(DishSignals signals, DateTime nowUtc, int cooldownDays)` — `Preference × RecencyFactor`; a disliked dish returns `DislikedScore = -1` (always last)
- [x] Failing tests: `Score_UnknownDish_IsNeutral`, `Score_EatenJustNow_IsZero`, `RecencyFactor_AfterCooldown_IsOne`, `RecencyFactor_HalfwayThroughCooldown_IsHalf`, `Score_Liked_RanksAboveUnknown`, `Score_LikedDishEatenYesterday_RanksBelowUnknown`, `Score_Disliked_BelowLikedEatenJustNow`, `Preference_TimesEatenAndInterest_AreCapped`, `RecencyFactor_FutureEatenAt_TreatedAsJustNow`, `RecencyFactor_CooldownBelowOne_Throws`
- [x] Implement → pass → Commit (prepared): `feat(domain): ranking calculator`

### Task 2.2: Taste entities & database — Completed
**Produces:**
- `DishReaction { Guid UserId; Guid DishId; bool Liked; DateTime UpdatedAtUtc }` — key (UserId, DishId)
- `CartItem { Guid UserId; Guid DishId; DateTime AddedAtUtc }` — key (UserId, DishId)
- `enum MealLogSource { Cart, Party }`; `MealLog { Guid Id; Guid UserId; Guid DishId; DateTime EatenAtUtc; MealLogSource Source; List<Guid> ClearedCart }` — `ClearedCart` stored as JSON (D-44); index (UserId, EatenAtUtc)
- `DishInterest { Guid UserId; Guid DishId; int Count; DateTime LastCountedAtUtc }` — key (UserId, DishId) (D-43)
- `UserSettings { Guid UserId; int CooldownDays = 7 }` — key UserId; a missing row means the defaults
- All `UserId` → `AspNetUsers` with cascade delete; all `DishId` → `Dishes` with restrict (dishes are never deleted).
- [x] Tests `TasteEntities_CanSaveAndLoad`, `CartItem_SameDishTwice_IsRejected`, `DeletingUser_RemovesTheirTasteData` (on `Aklena_Tests`); `DefaultCooldown_Is7` (Domain)
- [x] `dotnet ef migrations add TasteAndCart` (created, additive only) → applied to the dev DB by Nour (2026-12-12).
- [x] Commit (prepared): `feat(infra): taste and cart tables`

### Task 2.3: Reactions & settings — Completed
**Produces** (all `[Authorize]`, any role):
- `PUT /api/dishes/{id}/reaction {liked: bool}` → 204 · 404 if the dish is not published
- `DELETE /api/dishes/{id}/reaction` → 204 (also when there was none)
- `GET /api/me/settings` → `SettingsDto(int CooldownDays)` · `PUT /api/me/settings {cooldownDays}` → 204 · 400 outside 1–60 (D-45)
- [x] Tests: `Reaction_LikeThenDislike_KeepsLast`, `Reaction_Clear_IsIdempotent`, `Reaction_IsPerUser`, `Reaction_UnpublishedDish_Returns404`, `Reaction_UnknownDish_Returns404`, `Reaction_WithoutLiked_Returns400`, `Reaction_Anonymous_Returns401`, `Settings_Default_Is7`, `Settings_Update_IsSaved`, `Settings_ArePerUser`, `Settings_OutOfRange_Returns400`, `Settings_Missing_Returns400`, `Settings_Anonymous_Returns401`
- [x] Commit (prepared): `feat(taste): reactions and settings`

### Task 2.4: Cart, "we'll eat it", undo, history — Completed
**Produces** (all `[Authorize]`):
- `GET /api/cart` → `CartItemDto(Guid DishId, string NameAr, string? ImageUrl, DateTime AddedAtUtc)[]`, newest first; only published dishes
- `PUT /api/cart/{dishId}` → 204 (adding twice keeps one item) · 404 not published · 400 when the cart has 30 dishes (D-45). Counts interest at most once per dish per UTC day (D-43).
- `DELETE /api/cart/{dishId}` → 204
- `POST /api/cart/{dishId}/eat` → 200 `EatResultDto(Guid MealLogId, DateTime UndoUntilUtc)` · 404 if the dish is not in the cart. Creates `MealLog(Source=Cart)` with a snapshot of the cart, then clears the cart (D-20, D-44).
- `POST /api/meals/{id}/undo` → 204 within 30 s of `EatenAtUtc` (server clock) · 400 after · 404 if not the caller's. Deletes the log and puts back the snapshot's dishes that are still published.
- `GET /api/meals?page&pageSize` → `PagedResult<MealLogDto(Guid Id, Guid DishId, string DishNameAr, DateTime EatenAtUtc, string Source)>` (named `MealLogDto` because `MealDto` is the TheMealDB shape), newest first, own meals only
- [x] Tests: `Cart_AddTwice_KeepsOneItem`, `Cart_NewestFirst`, `Cart_AddUnpublished_Returns404`, `Cart_Full_Returns400`, `Cart_Remove_IsIdempotent`, `Cart_IsPerUser`, `Cart_HidesDishThatIsNoLongerPublished`, `Cart_Add_CountsInterestOncePerDay`, `Cart_Anonymous_Returns401`, `Eat_LogsMealAndClearsCart`, `Eat_DishNotInCart_Returns404`, `Eat_DishNoLongerPublished_Returns404`, `Undo_Within30Seconds_RestoresCartAndRemovesMeal`, `Undo_After30Seconds_Returns400`, `Undo_At30Seconds_StillWorks`, `Undo_SkipsDishesReAddedOrNoLongerPublished`, `Undo_OtherUsersMeal_Returns404`, `History_NewestFirst_OwnMealsOnly`, `History_Paging`, `Meals_Anonymous_Returns401`
- Tests control time with a small `TestClock : TimeProvider` (no new package), only for the 30 s undo. Token checks use the real clock, so ranking and cooldown tests seed past `EatenAtUtc` values instead of moving the clock by days.
- [x] Commit (prepared): `feat(taste): cart, meals and undo`

### Task 2.5: Ranked browse & pick-for-me — Completed
**Produces:**
- `GET /api/dishes` (same filters and paging): anonymous → ordered by `NameAr` as today; logged in → ordered by `RankingCalculator.Score` with the user's cooldown, ties by `NameAr` (computed in memory: D-42)
- `GET /api/dishes/pick?region&cuisineId` [Authorize] → `DishSummaryDto`, random among the top 5 after filters, never a disliked dish · 404 when nothing matches
- `GET /api/dishes/{id}` → `DishDetailsDto` + `bool? MyLiked`, `bool InCart` (null / false for visitors)
- [x] Tests: `List_LoggedIn_EatenTodayDropsToBottom`, `List_LoggedIn_LikedFirst`, `List_LoggedIn_DislikedLast`, `List_LoggedIn_CooldownSettingApplies`, `List_LoggedIn_KeepsFiltersAndPaging`, `List_Anonymous_StillByArabicName`, `Pick_ReturnsOneOfTop5`, `Pick_NeverDisliked`, `Pick_NothingMatches_Returns404`, `Pick_Anonymous_Returns401`, `Details_LoggedIn_ShowsMyReactionAndCart`
- [x] Commit (prepared): `feat(catalog): personal ranking and pick`

### Task 2.6: React — Completed
**Files:** `src/pages/{Cart,History,Settings}.tsx`, `DishDetails.tsx`, `Browse.tsx`, `Layout.tsx`, `api/types.ts`, `api/client.ts` (add `DELETE` to the allowed methods)
- [x] Dish page: like / dislike (press again to clear), add to / remove from cart (logged in only; visitors see "log in").
- [x] Cart page: list, remove, "هناكله" per dish → 30 s undo bar with a countdown.
- [x] History page with paging; settings page (cooldown 1–60).
- [x] Browse: "اختارلي" button (logged in) opens the picked dish.
- [x] `npm run build` + `npm run lint` clean; manual check → Commit (prepared): `feat(client): taste, cart and history pages`
- [x] Also: log out when the token expires (the public list would otherwise show the visitor view under a logged-in header)

### Task 2.7: Phase close — Completed
- [x] `dotnet test` all green; `npm run build` clean.
- [x] Manual: like 2 dishes, dislike 1 → order changes; add 3 to cart → eat one → it drops, cart empty → undo → back; history shows it; cooldown 1 day → order changes.
- [x] Update `04-worklog.md` + checkboxes → demo to Nour (2026-12-12, on `Aklena_Tests`)
- [x] Phase 3 approval from Nour (2026-12-12)

# Phase 3: Content & filters — Completed

**Objective:** find a dish by what is at home, by time and effort; see ingredients and a shopping list; users add their own preparation methods.
**Scope:** ingredients (import, translate, staples), fridge / time / effort filters, shopping list, preparation methods with admin review, React for all of it.
**Dependencies:** Phase 2 (done); D-46..D-54 (Approved 2026-12-12); Nour's approval to apply two migrations (`Ingredients`, `PreparationMethods`) to the dev DB.
**Deliverables:** API with passing tests; dish page with ingredients and preparation methods; fridge and time / effort filters; cart shopping list; admin pages for ingredients and preparation methods.
**Completion criteria:** all tests pass on Nour's machine; Task 3.9 manual checklist done; demo approved.

### Review focus (Phase 3)
1. Onions, Red Onions and Onion all match "بصل" in the fridge once "counts as" is set → Task 3.1 `FridgeMatch_CountsAsMainIngredient`, Task 3.4 `Fridge_MatchesThroughMainIngredient`
2. Re-import and the "fill ingredients" action never duplicate ingredients and never overwrite the admin's edits → Task 3.2 `Import_SameIngredientTwice_IsOneIngredient`, `FillIngredients_SkipsDishesThatHaveThem`
3. Staples never make a dish look less makeable and never appear as missing → Task 3.4 `Fridge_StaplesDoNotCount`, Task 3.5 `ShoppingList_StaplesNeverMissing`
4. `have`, `maxMinutes`, `effort` are validated and bounded (max 50 ids) → Task 3.4 `Fridge_TooManyIds_Returns400`
5. Unreviewed preparation methods are never visible to others; only the author's display name is shown → Task 3.6 `Methods_PendingHiddenFromOthers`, `Methods_ShowDisplayNameNotEmail`
6. A user cannot delete or see another user's pending method → Task 3.6 `Methods_DeleteOthers_Returns404`

### File structure (new)
```
src/Aklena.Domain/        Catalog/{Ingredient, DishIngredient}.cs; Content/{PreparationMethod, MethodStatus}.cs
src/Aklena.Application/   Catalog/{IngredientService, IngredientImport}.cs, Catalog/CatalogQueries.cs (filters, fridge, ingredients on details)
                          Taste/ShoppingListService.cs; Content/PreparationMethodService.cs; Dtos for each
                          Catalog/Dtos/MealDto.cs (+ ingredients)
src/Aklena.Infrastructure/MealDb/{MealDbModels, TheMealDbClient}.cs (strIngredient1..20 / strMeasure1..20)
                          Persistence/Configurations/{Ingredient, DishIngredient, PreparationMethod}Configuration.cs
                          Persistence/Migrations/*_Ingredients.cs, *_PreparationMethods.cs
src/Aklena.Api/           Controllers/{Ingredients, AdminIngredients, PreparationMethods, AdminPreparationMethods}Controller.cs; Dishes/Cart/AdminDishes/AdminImports (new actions)
tests/Aklena.Domain.Tests/Catalog/IngredientTests.cs, Catalog/FridgeMatchTests.cs
tests/Aklena.Api.Tests/   {IngredientTables, IngredientImport, AdminIngredients, Filters, ShoppingList, PreparationMethods}Tests.cs
client/src/pages/         admin/{Ingredients, Methods}.tsx; DishDetails (ingredients, methods), Browse (fridge, time, effort), Cart (shopping list)
```

### Task 3.1: Ingredient entities & database — Completed
**Produces:**
- `Ingredient { int Id; string? NameAr; string? NameEn; bool IsStaple; int? MainIngredientId; string SearchText }` — at least one name; unique `NameEn` when not null (filtered unique index); `NameAr` not unique (D-46); `MainIngredientId` → another ingredient that has none itself (one level, D-54)
- `DishIngredient { Guid DishId; int Position; int IngredientId; string? QuantityEn; string? QuantityAr }` — key (DishId, Position), index on IngredientId; dish → cascade, ingredient → restrict
- Domain helper `FridgeMatch.Percent(IEnumerable<(int MainId, bool IsStaple)> dishIngredients, IReadOnlySet<int> have)` → `int?` (null when the dish has no non-staple ingredient); `MainId` = `MainIngredientId ?? Id`
- [x] Tests: `Ingredient_NeedsAName`, `Ingredient_SearchText_IsNormalized` (Domain); `FridgeMatch_AllAvailable_Is100`, `FridgeMatch_StaplesIgnored`, `FridgeMatch_DuplicateIngredientCountsOnce`, `FridgeMatch_OnlyStaples_IsNull`, `FridgeMatch_CountsAsMainIngredient`, `Ingredient_MainCannotHaveAMain` (Domain); `Ingredients_CanSaveAndLoad`, `Ingredient_SameEnglishNameTwice_IsRejected` (DB); also `Ingredient_NameTooLong_Throws`, `Ingredient_CannotCountAsItself`, `Ingredient_SameArabicName_IsAllowed`, `Ingredient_UsedByADish_CannotBeDeleted`
- [x] `dotnet ef migrations add Ingredients` (created, additive only) → applied to the dev DB by Nour (2026-12-12).
- [x] Commit: `feat(infra): ingredient tables`

### Task 3.2: Ingredients from TheMealDB — Completed
**Produces:**
- `MealDto` + `IReadOnlyList<MealIngredientDto(string Name, string? Measure)>`, read from `strIngredient1..20` / `strMeasure1..20` (blank ones skipped, trimmed)
- Import saves them (`IngredientImport`): existing ingredient by English name (case-insensitive, extra spaces ignored) or a new one with `NameAr = null`; quantity → `QuantityEn`; a name or quantity over 100 characters fails that meal only; a race on a new ingredient name → 409
- `POST /api/admin/imports/ingredients` [Admin] → `{ filled, failed, errors }`: for imported dishes with an `ExternalId` and no ingredients only (D-47); stops with 502 at the first TheMealDB failure (each call would otherwise wait 10 s); a race with another fill → 409
- [x] Tests: `Import_SavesIngredientsInOrder`, `Import_SameIngredientTwice_IsOneIngredient`, `Import_ReusesExistingIngredient_IgnoringCase`, `Import_IngredientTooLong_FailsThatMealOnly`, `Import_WhenAnotherImportAddsSameIngredientFirst_Returns409`, `FillIngredients_FillsOnlyDishesWithout`, `FillIngredients_SkipsDishesThatHaveThem`, `FillIngredients_MealGone_IsReported`, `FillIngredients_WhenUpstreamFails_Returns502`, `FillIngredients_WhenAnotherFillSavesFirst_Returns409`, `FillIngredients_NotAdmin_IsRefused` (403 / 401); `GetMeal_ReadsIngredientsInOrder_SkipsBlank`, `GetMeal_NoIngredientFields_IsEmpty` in `TheMealDbClientTests`
- [x] Commit: `feat(import): ingredients from TheMealDB`

### Task 3.3: Admin ingredients & dish ingredients — Completed
**Produces** (all `[Admin]` unless noted; `IngredientAdminService`):
- `GET /api/admin/ingredients?untranslated&search&page` → untranslated first, then most used (`DishCount`), then English name; `GET /api/admin/ingredients/{id}`
- `POST /api/admin/ingredients {nameAr, nameEn, isStaple, mainIngredientId}` → 201 (for Egyptian dishes added by hand); `PUT /api/admin/ingredients/{id}` same body → 204 · 409 if the English name is taken (any case) · 400 no name / unknown main / main that counts as another / ingredient that others count as / itself (D-54)
- `GET` + `PUT /api/admin/dishes/{id}/ingredients {items: [{ingredientId, quantityEn, quantityAr}]}` → replaces the list in request order (max 40, rows updated in place by position); 400 unknown ingredient (old list kept) · 404 unknown dish. A separate resource instead of `AdminDishDto + Ingredients`, so the dish list stays light.
- `GET /api/dishes/{id}` + `Ingredients: [{id, mainId, name, nameIsArabic, quantity, isStaple}]` (Arabic name and quantity when present, else English) — public
- [x] Tests (`AdminIngredientsTests`, 20): `AdminIngredients_UntranslatedFirst`, `AdminIngredients_MostUsedFirst_AmongUntranslated`, `AdminIngredients_Create_Returns201`, `AdminIngredients_Create_NoName_Returns400`, `AdminIngredients_Update_IsSaved`, `AdminIngredients_DuplicateEnglishName_Returns409`, `AdminIngredients_SameArabicName_IsAllowed`, `AdminIngredients_MainOfMain_Returns400`, `AdminIngredients_IngredientWithDependents_CannotCountAsAnother_Returns400`, `AdminIngredients_CannotCountAsItself_Returns400`, `AdminIngredients_UnknownMain_Returns400`, `AdminIngredients_UnknownId_Returns404`, `AdminIngredients_NotAdmin_IsRefused` (403 / 401), `DishIngredients_Replace_KeepsOrder`, `DishIngredients_UnknownIngredient_Returns400`, `DishIngredients_TooMany_Returns400`, `DishIngredients_UnknownDish_Returns404`, `Details_ShowsIngredients_ArabicWhenTranslated`, `Details_NoIngredients_IsEmptyList`
- [x] Commit: `feat(admin): ingredients`

### Task 3.4: Fridge, time & effort filters — Completed
**Produces:**
- `GET /api/ingredients?search` → up to 20 **main**, non-staple ingredients used (directly or through "counts as") by published dishes, most used first; search also matches an ingredient that counts as the main one; `?ids=1,2` → those ingredients (for saved fridge chips) — public
- `DishFilter(Region, CuisineId, Search, MaxMinutes, Effort, Have)` + `DishFilter.ParseIds` (comma-separated, ids > 0, max 50 → else 400)
- `GET /api/dishes` + `have`, `maxMinutes` (1–1440), `effort`; with `have`: only dishes with ≥ 1 match, ordered by % then ranking / name (stable sort); `DishSummaryDto` + `int? MatchPercent` (D-49, D-50)
- `GET /api/dishes/pick` accepts the same three filters (D-50) and skips dishes eaten in the last 24 hours while any other dish matches (D-53)
- [x] Tests (`FilterTests`, 23 cases): `Filter_MaxMinutes_HidesSlowAndUnknown`, `Filter_Effort`, `Filter_MaxMinutes_OutOfRange_Returns400`, `Fridge_OrdersByPercent`, `Fridge_StaplesDoNotCount`, `Fridge_MatchesThroughMainIngredient`, `Fridge_NoMatch_IsHidden`, `Fridge_DishWithoutIngredients_IsHidden`, `Fridge_TooManyIds_Returns400`, `Fridge_BadId_Returns400`, `Fridge_Ties_KeepPersonalRanking`, `Fridge_CombinesWithOtherFilters`, `Pick_KeepsNewFilters`, `Pick_SkipsDishEatenToday`, `Pick_OnlyDishEatenToday_StillPicksIt`, `IngredientSearch_OnlyUsedByPublishedDishes`, `IngredientSearch_FindsMainThroughCountsAs`, `IngredientSearch_HidesStaples`, `IngredientSearch_ByIds`, `IngredientSearch_AtMost20`
- [x] Commit: `feat(catalog): fridge, time and effort filters`

### Task 3.5: Shopping list — Completed
**Produces:** `GET /api/cart/shopping-list?have` [Authorize] → `[{ingredientId, name, nameIsArabic, isStaple, have, uses: [{dishId, dishNameAr, ingredientName, quantity}]}]`, one line per main ingredient across the cart's published dishes, missing first; staples (itself or its main) are always "have"; the client shows missing only by default when `have` is set (D-17, D-51) — `ShoppingListService`
- [x] Tests (`ShoppingListTests`, 9): `ShoppingList_MergesSameIngredient`, `ShoppingList_MergesThroughMainIngredient`, `ShoppingList_MarksWhatYouHave`, `ShoppingList_StaplesNeverMissing`, `ShoppingList_EmptyCart_IsEmpty`, `ShoppingList_IsPerUser`, `ShoppingList_SkipsUnpublishedDish`, `ShoppingList_BadHave_Returns400`, `ShoppingList_Anonymous_Returns401`
- [x] Commit: `feat(taste): shopping list`

### Task 3.6: Preparation methods (API) — Completed
**Produces** (D-52):
- `PreparationMethod { Id, DishId, UserId, Title, Instructions, MethodStatus Status, CreatedAtUtc, ReviewedAtUtc? }` (`Domain/Content`), `Submit` trims and checks 3–100 / 20–4000; migration `PreparationMethods` → applied to the dev DB (2026-12-12, per Nour's instruction)
- `IUserDirectory` (Application) / `UserDirectory` (Infrastructure): display names without exposing Identity or emails
- `GET /api/dishes/{id}/methods` → published ones + the caller's own in any status `{id, title, instructions, authorName, status, isMine, createdAtUtc}`; 404 if the dish is not published
- `POST /api/dishes/{id}/methods` [Authorize] → 201 · 400 limits / 3 pending · 404 dish not published; `DELETE /api/methods/{id}` [Authorize] → 204 own only, 404 otherwise
- `GET /api/admin/methods?status&page` (oldest first), `POST /api/admin/methods/{id}/publish`, `POST /api/admin/methods/{id}/reject` [Admin]
- [x] Tests: domain `PreparationMethodTests` (8); API `PreparationMethodsTests` (18): `Methods_Submit_IsPending`, `Methods_PendingHiddenFromOthers`, `Methods_AuthorSeesOwnPending`, `Methods_Publish_ShowsToEveryone`, `Methods_ShowDisplayNameNotEmail`, `Methods_FourthPending_Returns400`, `Methods_TooShort_Returns400`, `Methods_StepsOf19CharsAfterTrim_Returns400`, `Methods_DishNotPublished_Returns404`, `Methods_DeleteOwn_IsGone`, `Methods_DeleteOthers_Returns404`, `Methods_Reject_HidesPublished`, `Methods_AdminQueue_OldestFirst`, `Methods_AdminOnly`, `Methods_AdminUnknownId_Returns404`, `DeletingUser_RemovesTheirMethods`
- [x] Commit: `feat(content): preparation methods`

### Task 3.7: React — admin — Completed
**Files:** `pages/admin/{Ingredients,Methods}.tsx`, `components/IngredientSearch.tsx` (shared search), `pages/admin/EditDish.tsx` (ingredient rows), `pages/admin/Import.tsx` ("fill ingredients" button), `Layout.tsx`, `App.tsx`, `labels.ts`, `styles.css`, `api/types.ts` (all Phase 3 types)
- [x] Ingredients page: untranslated first, edit Arabic / English name, staple and "counts as", add new.
- [x] Dish edit: ingredient rows (pick an ingredient, quantities, remove; order = order of the rows).
- [x] Methods queue: read, publish, reject.
- [x] `npm run build` + `npm run lint` clean; manual check (test DB) → Commit: `feat(client): admin ingredients and methods`

### Task 3.8: React — users — Completed
**Files:** `fridge.ts` (localStorage + `have`), `components/{FridgePicker,ShoppingList,PreparationMethods}.tsx`, `pages/{Browse,Cart,DishDetails}.tsx`, `styles.css`
- [x] Fridge picker: search ingredients, chips, kept in the address and localStorage; match % on cards. (Saved in localStorage; the filter is on only while the address has `have`, through a toggle, so dishes without ingredient data never vanish silently.)
- [x] Time and effort selects; pick keeps every filter.
- [x] Cart shopping list: missing only by default when the fridge has items (D-17), toggle to all.
- [x] Dish page: ingredients; "other preparation methods" with author name; submit form (logged in); own pending shown as "مستنية مراجعة".
- [x] `npm run build` + `npm run lint` clean; manual check (test DB) → Commit: `feat(client): ingredients, filters and methods`

### Task 3.9: Phase close — Completed
- [x] `dotnet test` all green (339: 85 domain + 254 API, 0 warnings); `npm run build` + `npm run lint` clean.
- [x] Manual: import Egypt → fill ingredients → translate 5 ingredients, mark salt as staple, set Onions "counts as" Onion → pick 3 ingredients in the fridge → dishes ordered by %; time ≤ 30 → only quick dishes; 2 dishes in the cart → shopping list merges and "missing only" hides what you have; submit a method → hidden from another user → admin publishes → shown with author name. (Partly clicked on the test DB, see the 3.7 / 3.8 worklog entries; not yet exercised in a browser: fill ingredients, "counts as" in the fridge, ordering by % with 3 items, time ≤ 30, pick with filters, a 2-dish shopping list, hidden from another user, a published method on the dish page. The full run on the dev DB with real TheMealDB data is the demo.)
- [x] Update `04-worklog.md` + checkboxes → demo to Nour → Phase 3 approved and Phase 4 started by Nour (2026-12-12).

# Phase 4: Party — In Progress

**Objective:** the household decides together: the host opens a party, shares a link, everyone (users or guests with a name only) adds dishes to one shared cart with live counts, the host presses "we'll eat it".
**Scope:** party, participants and party cart; guest token scoped to one party; live updates with SignalR; host-only decision logged for registered participants; closing on decision or after 3 h; React pages.
**Dependencies:** Phase 3 approved (Task 3.9 demo); D-56..D-63 and the two new packages (`@microsoft/signalr`, `Microsoft.AspNetCore.SignalR.Client`, D-62) approved by Nour 2026-12-12.
**Deliverables:** API with passing tests (incl. guest isolation and hub tests); party pages: create, share link, join as guest or user, live shared cart, host decision.
**Completion criteria:** all tests pass; Task 4.7 manual checklist done; a real party at home ends with a decision in < 5 min (BRD success measure); demo approved.

### Review focus (Phase 4)
1. A guest token never works on any user endpoint (cart, history, settings, reactions, pick, methods, admin) → Task 4.2 `GuestToken_RejectedByUserEndpoints` (a theory over every `[Authorize]` route), `GuestToken_OnDishList_IsVisitor`
2. A member of party A (guest or user) cannot read or change party B → Task 4.2 `Party_OtherParty_Returns404`, Task 4.5 `Hub_WatchOtherParty_Fails`
3. Only the host decides; anyone removes only their own line → Task 4.4 `Decide_NotHost_Returns403`, Task 4.3 `PartyCart_RemoveOthersLine_Returns404`
4. The decision is logged once for every registered participant, never for guests, and personal carts stay as they were → Task 4.4 `Decide_LogsEveryRegisteredParticipant`, `Decide_GuestsGetNothing`, `Decide_PersonalCartsUntouched`
5. A party closes on decision and after 3 h without activity; a closed party refuses writes → Task 4.4 `Party_InactiveThreeHours_Closes`, `ClosedParty_Write_Returns409`
6. Names only, never emails; the link code is 128 random bits → Task 4.2 `Party_ShowsDisplayNamesNotEmails`, Task 4.1 `PartyCode_Is22UrlSafeChars`

### File structure (new)
```
src/Aklena.Domain/        Parties/{Party, PartyParticipant, PartyCartItem, PartyStatus, PartyCode}.cs
src/Aklena.Application/   Parties/{PartyService (incl. the party cart), PartyCaller, IPartyNotifier}.cs, Parties/Dtos/PartyDtos.cs
src/Aklena.Infrastructure/Persistence/Configurations/PartyConfiguration.cs (all three configurations)
                          Persistence/Migrations/*_Parties.cs; Identity/GuestTokenService.cs
src/Aklena.Api/           Auth/{AuthSetup (guest scheme, PartyMember policy), CurrentParticipant}.cs
                          Controllers/PartiesController.cs; Hubs/{PartyHub, SignalRPartyNotifier}.cs
tests/Aklena.Domain.Tests/Parties/PartyTests.cs
tests/Aklena.Api.Tests/   Persistence/PartyTablesTests.cs; {PartyJoin, GuestIsolation, PartyCart, PartyDecide, PartyHub}Tests.cs
client/src/               party.ts (guest token per party code); pages/{NewParty, JoinParty, PartyRoom}.tsx
```

### Task 4.1: Party entities & database — Completed
**Produces** (D-56, D-57):
- `Party { Id, HostUserId, Code, Status (Open / Decided / Ended), CreatedAtUtc, LastActivityUtc, DecidedDishId?, ClosedAtUtc? }` with `Join`, `Touch(now)`, `IsInactive(now)` (3 h), `Decide(dishId, now)`, `End(now)`; the host is a participant from the start
- `PartyParticipant { Id, PartyId, UserId?, GuestName?, JoinedAtUtc }` (exactly one of user / guest name; one row per user per party); `PartyCartItem { PartyId, DishId, ParticipantId, AddedAtUtc }`
- `PartyCode.New()`: 16 random bytes → 22 base64url characters
- Configurations (unique code, unique (party, user) and (party, guest name) filtered, check "user or guest", cascade paths checked), migration `Parties` → applied to the dev DB. Deleting the host removes their parties; the participant → user link is no-action, because SQL Server refuses two cascade paths to the same table (there is no account deletion in the app).
- [x] Domain tests (`PartyTests`): `Party_Create_HostIsParticipant`, `Party_Join_TwentyFirst_Throws`, `Party_GuestName_TrimmedAndLimited`, `Party_GuestName_DuplicateIgnoringCase_Throws`, `Party_IsInactive_AfterThreeHours`, `Party_Decide_ClosesIt`, `Party_Closed_RefusesJoin`, `PartyCode_Is22UrlSafeChars` (+ rejoin, full party rejoin, last activity, close after 3 h, end without a dish, closed never inactive)
- [x] DB tests (`PartyTablesTests`): `Party_SavesWithParticipantsAndCart`, `Party_CodeIsUnique`, `DeletingHost_RemovesTheirParties`, `DeletingParty_RemovesParticipantsAndLines`, `Party_SameUserTwice_RejectedByDb`, `Party_UserAndGuestNameTogether_RejectedByDb` (`DeletingParticipantUser_RemovesTheirLines` dropped: see the no-action link above)
- [x] Commit: `feat(party): entities and tables`

### Task 4.2: Create, join, guest token — Completed
**Produces** (D-57, D-58):
- Second JWT scheme `Party` (audience `aklena-party`, claims `pid` + `party`, no `sub`, 4 h) + `GuestTokenService`; policy `PartyMember` accepts both schemes; every existing endpoint stays on the default scheme
- `POST /api/parties` [user] → 201 `{code, ...}` (or the host's open party) · `GET /api/parties/{code}/preview` (anonymous) → host display name + status, 404 unknown code
- `POST /api/parties/{code}/join` → user: no body, joins with their account (joining twice = same participant); visitor: `{guestName}` → `{participantId, guestToken}` · 400 name · 409 full / closed / name taken
- `GET /api/parties/{code}` [PartyMember] → status, isHost, participants (names), cart lines with counts and who added them, decided dish
- [x] Tests (`PartyJoinTests`, `GuestIsolationTests`): `Party_Create_Returns201WithCode`, `Party_CreateTwice_ReturnsTheOpenOne`, `Party_Join_AsUser`, `Party_Join_AsGuest_GetsToken`, `Party_JoinTwice_SameParticipant`, `Party_Join_Full_Returns409`, `Party_ShowsDisplayNamesNotEmails`, `Party_NotMember_Returns403`, `Party_OtherParty_Returns404`, `GuestToken_RejectedByUserEndpoints` (19 routes), `GuestToken_OnDishList_IsVisitor`, `GuestToken_WrongSignature_Returns401` (+ create after closed, preview, name taken, no name, closed, no token, unknown code, host view, guest token works on its own party)
- [x] Commit: `feat(party): create, join and guest token`

### Task 4.3: Party cart — Completed
**Produces** (D-59): `PUT /api/parties/{code}/cart/{dishId}` → 204 (adding twice = no-op; published dishes only; max 30 dishes) · `DELETE` → 204 own line only, 404 otherwise · each change counts as activity; a registered participant's add counts interest (D-43)
- [x] Tests (`PartyCartTests`): `PartyCart_Add_CountsPeople`, `PartyCart_AddTwice_IsOne`, `PartyCart_UnpublishedDish_Returns404`, `PartyCart_ThirtyFirstDish_Returns400`, `PartyCart_RemoveOwn`, `PartyCart_RemoveOthersLine_Returns404`, `PartyCart_UserAdd_CountsInterestOncePerDay`, `PartyCart_GuestAdd_NoSignal` (+ closed party 409, add is activity, not member 403, no token 401, guest of another party 404; domain `Party_Touch_OpenMovesLastActivity_ClosedThrows`)
- [x] Commit: `feat(party): shared cart`

### Task 4.4: Decide, end, inactivity — Completed
**Produces** (D-60, D-61): `POST /api/parties/{code}/decide {dishId}` [host] → 204: a `MealLog` (`Party`) per registered participant, party `Decided` · `POST /api/parties/{code}/end` [host] → 204 · on every use: inactive for 3 h → closed · writes on a closed party → 409, reads still work for members
- [x] Tests (`PartyDecideTests`): `Decide_NotHost_Returns403`, `Decide_DishNotInPartyCart_Returns400`, `Decide_AnyDishNotOnlyTop`, `Decide_LogsEveryRegisteredParticipant`, `Decide_GuestsGetNothing`, `Decide_PersonalCartsUntouched`, `Decide_ClosesParty`, `ClosedParty_Write_Returns409`, `ClosedParty_MembersCanStillRead`, `Party_InactiveThreeHours_Closes`, `Party_ActivityKeepsItOpen`, `End_ByHost_ClosesWithoutMeal` (+ missing dish 400, shows in history as Party, a party meal cannot be undone, end not host 403, viewing is not activity, start after inactive creates a new party)
- [x] Commit: `feat(party): decide and close`

### Task 4.5: Live updates (SignalR) — Completed
**Produces** (D-62): hub `/hubs/party` with `Watch(code)` (members only, both schemes, token from the query string on this path only); `IPartyNotifier` (Application) → `SignalRPartyNotifier` (Api) sends `PartyChanged` to the party's group after join, add, remove, decide, end
- [x] Tests (`PartyHubTests`, SignalR client over the test server): `Hub_Member_GetsPartyChangedOnAdd`, `Hub_GetsPartyChangedOnDecide`, `Hub_WatchOtherParty_Fails`, `Hub_NoToken_Fails`, `Hub_GuestToken_Works` (+ on join, remove, end; other party's change not received; user not joined and unknown code fail with our message; token in the query string works on the hub; `QueryStringToken_OnApi_Returns401`)
- [x] Commit: `feat(party): live updates`

### Task 4.6: React — party — Completed
**Files:** `party.ts` (guest token per party code in localStorage, kept after the party closes so a guest still sees the decision; removed when expired or refused with 401 / 404; also the `usePartyHub` hook), `pages/{NewParty, JoinParty, PartyRoom}.tsx`, `api/client.ts` (party token for party calls), `Layout.tsx`, `App.tsx`, `api/types.ts`; package `@microsoft/signalr`
- [x] Start a party (logged in) → link with a copy button; join page: user joins with one click, visitor types a name.
- [x] Party room: participants, shared cart with counts and who added each dish, add from a dish search, remove own lines, live updates; host sees "هناكل ده" (with "متأكد؟"), and "خلّص اللمّة"; closed / decided state shown to everyone.
- [x] `npm run build` + `npm run lint` clean; manual check (test DB, one browser + direct API calls as the second person, see worklog) → Commit: `feat(client): party`

### Task 4.7: Phase close — In Progress (demo passed 2026-12-22; the party at home is left)
- [x] `dotnet test` all green (451: 105 domain + 346 API, 0 warnings); `npm run build` + `npm run lint` clean.
- [x] Manual: user A starts a party → copies the link → user B joins → a guest joins in a private window with a name → all three add dishes, counts update live on every screen → B removes their own line, cannot remove A's → the guest's token does not open `/api/cart` → A picks a dish that is not the top one → A's and B's history show it (source Party), the guest has none, A's personal cart is unchanged → the party shows as closed for everyone; a second party left alone 3 h (clock moved in a test) closes.
  - [x] Covered by API tests: B cannot remove A's line (`PartyCart_RemoveOthersLine_Returns404`), the guest token does not open `/api/cart` (`GuestToken_RejectedByUserEndpoints`), history shows Party for users and nothing for guests, personal carts unchanged (`Decide_*`), 3 h close (`Party_InactiveThreeHours_Closes`).
  - [x] Clicked on the test DB in one browser with direct API calls as the second person (Task 4.6 worklog).
  - [x] The full run with three screens (two accounts + a private window) on the dev DB is the demo (2026-12-22, done by Nour, passed).
- [x] Simultaneous requests no longer return 500 (2026-12-15), `PartyRaceTests`: `Join_SameGuestNameAtOnce_SecondReturns409`, `Join_SameUserAtOnce_BothGetTheSameParticipant`, `Add_SameDishAtOnce_IsOneLine`, `Remove_SameLineAtOnce_SecondReturns404`. All green: 455 (105 domain + 350 API), 0 warnings.
- [x] D-65 (2026-12-15): simultaneous changes follow the party rules, no migration. `PartyRaceTests`: `Join_LastPlaceAtOnce_SecondReturns409`, `Add_LastDishAtOnce_SecondReturns400`, `Decide_TwiceAtOnce_LogsTheFirstOnly`, `Join_WhileTheHostDecides_Returns409`, `Decide_WhileSomeoneJoins_LogsTheirMealToo`, `Add_WhileTheHostDecides_Returns409`, `Add_DifferentDishesAtOnce_SavesBoth`, `Join_NineteenGuestsAtOnce_AllGetIn`, `View_InactivePartyAtOnce_BothSeeItEnded`, `Start_WhileTheInactivePartyIsClosed_CreatesANewOne`; `PartyJoinTests`: `Party_Join_GuestNameSameForTheDatabase_Returns409`. All green: 467 (105 domain + 362 API), 0 warnings.
- [x] Personal cart, same dish added twice at once (2026-12-15): `Cart_AddSameDishAtOnce_KeepsOneItem`, `Cart_AddWhileInterestIsStored_SavesTheItem`. All green: 469 (105 domain + 364 API), 0 warnings.
- [x] Reaction, settings, eat and undo sent twice at once (2026-12-15): `Reaction_TwoAtOnce_KeepsTheLastSaved`, `Settings_TwoAtOnce_KeepsTheLastSaved`, `Eat_TwiceAtOnce_LogsOneMeal`, `Undo_TwiceAtOnce_RestoresTheCartOnce`. All green: 473 (105 domain + 368 API), 0 warnings.
- [x] Update `04-worklog.md` + checkboxes → demo to Nour (2026-12-22, passed)
- [ ] A real party at home ends with a decision in < 5 min: other devices cannot open `localhost`, so it waits for the addresses of Phase 5
- [x] Phase 5 approval from Nour (2026-12-22)

# Improvements: fridge — In Progress (approved by Nour 2026-12-15; separate from Phase 4)

**Spec:** `05-fridge-improvements.md`, D-66, D-67, D-68. No migration.

### Task I.1: Fridge matching fixes + filters layout — Completed
**Files:** `Catalog/{FridgeIds,CatalogQueries}.cs`, `Taste/ShoppingListService.cs`, `client/src/styles.css`, `client/src/pages/DishDetails.tsx`
- [x] Tests first: `Fridge_CountsAsStaple_DoesNotCount`, `Fridge_SavedIdNowCountsAsMain_StillMatches`, `Pick_SavedIdNowCountsAsMain_StillMatches` (`FilterTests`); `ShoppingList_SavedIdNowCountsAsMain_IsHave` (`ShoppingListTests`); `Details_CountsAsStaple_IsStaple` (`AdminIngredientsTests`)
- [x] Four filters in one row on wide screens, checked in the browser at 375, 1024 and 1280 px
- [x] Commit: `fix(fridge): staples and saved ingredients match through the main one`

### Task I.2: Known ingredients — Completed
**Files:** `Catalog/{KnownIngredients,IngredientAdminService}.cs`, `AdminIngredientsController.cs`, `client/src/pages/admin/Ingredients.tsx`
- [x] Tests first (`KnownIngredientsTests`): `KnownList_NamesAreUniqueAndArabic`, `KnownList_MainsAreInTheListAndCountAsNothing`, `FillKnown_FillsUntouched`, `FillKnown_KeepsAdminEdits`, `FillKnown_CreatesMissingMain`, `FillKnown_MainCountsAsAnother_SkipsTheLink`, `FillKnown_Twice_ChangesNothing`, `FillKnown_NotAdmin_IsRefused`; also `FillKnown_IgnoresCase`, `FillKnown_OthersCountAsIt_SkipsTheLink`, `FillKnown_SaysHowManyAreStillUntranslated`, `FillKnown_TwiceAtOnce_CreatesTheMainOnce`
- [x] Nour reviewed the Arabic names (`KnownIngredients.cs`), 2026-12-15
- [x] Commit: `feat(catalog): fill known ingredients`

### Task I.3: Missing ingredients on the card — Completed
**Files:** `Catalog/Dtos/CatalogDtos.cs`, `Catalog/CatalogQueries.cs`, `client/src/api/types.ts`, `client/src/pages/Browse.tsx`, `client/src/styles.css`
- [x] Tests first (`FilterTests`): `Fridge_ShowsMissing_InDishOrder`, `Fridge_Missing_AtMost3NamesAndFullCount`, `Fridge_Missing_LeavesOutStaples`, `Fridge_Missing_UsesMainNameOnce`, `Fridge_NothingMissing_IsEmpty`, `List_WithoutHave_HasNoMissing`
- [x] Commit: `feat(catalog): show what is missing for a dish`

### Task I.4: Close — In Progress
- [x] `dotnet test` all green (497: 105 domain + 392 API, 0 warnings); `npm run build` + `npm run lint` clean; worklog
- [x] Checked in the browser on the test DB with a copy of the dev DB's dishes and ingredients (button, Arabic search, %, "ناقصك", layout)
- [ ] Nour presses the button on the dev DB, then tries: "بصل" is found, believable %, "ناقصك" on the cards

---

# Improvements: look of the client — In Progress (code done, waiting for Nour to try it; approved by Nour 2026-12-15; separate from Phase 4)

**Decision:** D-69. No migration, no new packages. Behavior stays as it was; markup and styles change.
**Review focus:** works from 360 px to wide screens; long Arabic names; fewer than 5 dishes; keyboard and reduced motion; errors and empty lists still say what to do.

### Task U.1: Base — Completed
- [x] Colors, buttons, forms, cloths, the plate (`DishImage`), icons, dialog, header with the cart count, phone menu

### Task U.2: Food pages — Completed
- [x] Home tray, dish list with filters, fridge page, dish page, cart with shopping list and undo, history (test first: `History_HasDishImage`)

### Task U.3: Party, account, admin — Completed
- [x] Party tray and dialogs, guest join, login / register / settings, admin pages, 404

### Task U.4: Close — In Progress
- [x] `dotnet test`, `npm run build`, `npm run lint`; browser check on the test DB at phone and laptop size; worklog
- [x] From the try: the fridge always suggests 8 ingredients (test first: `IngredientSearch_FullFridgeStillLeaves20`)
- [ ] Nour tries it

## Improvements: Egyptian home dishes — Completed
**Decision:** D-70. No migration, no new packages.
**Review focus:** the recipes themselves (quantities, steps, times); pressing twice; nothing edited or rejected is touched.

### Task E.1: 30 dishes and the button — Completed
- [x] `HomeDishes` (30 recipes), their ingredients in `KnownIngredients`
- [x] `POST /api/admin/imports/home-dishes` (tests first: `HomeDishesTests`), button on the admin import page
- [x] `dotnet test`, build, lint; browser check on the test DB; worklog

### Task E.2: Photos — Completed
- [x] 23 open-license photos (`HomeDishPhotos`), each looked at, license checked at its source
- [x] The button fills a missing photo, never replaces one (tests first); photographer and license on the dish page
- [x] `dotnet test`, build, lint; browser check on the test DB; worklog

### Task E.3: Content — Completed
- [x] Press the button on the dev DB (30 added)
- [x] Press it again for the 23 photos
- [x] Publish the 23 with a photo (3 by Nour, 20 on Nour's request)
- [x] Photos for the last 7 (D-76)
- [x] Publish the 7 (on Nour's request)

### Task E.4: 71 more dishes (D-88) — Completed
- [x] Country and video link on a home dish, a photo is optional (tests first)
- [x] `MoreHomeDishes` (71 recipes), 41 photo credits, 21 names in `KnownIngredients`
- [x] Added to the dev DB as `PendingReview`; `dotnet test`; worklog
- [x] Photos for the other 30 (D-89): 18 of the dish, 12 of a close one; filled on the dev DB
- [x] Published: 13 by Nour, the other 58 together on 2026-12-21 at Nour's request

### Task E.5: 10 more dishes (D-90) — Completed
- [x] 10 recipes from Nour's list of 12 (كباب حلة and سمك فيليه were already there), with video, photo credit and 4 new ingredients
- [x] `dotnet test`; added to the dev DB as `PendingReview`; worklog
- [x] Published on 2026-12-21 at Nour's request

### Task E.6: سمك فيليه مشوي (D-91) — Completed
- [x] Recipe, video and photo credit; `dotnet test`; added to the dev DB as `PendingReview`; worklog
- [x] Published on 2026-12-21 at Nour's request

### Task E.7: 9 more dishes (D-93) — Completed
- [x] 9 recipes from Nour's list, with video, 8 photo credits and 3 new ingredients
- [x] `dotnet test`; added to the dev DB as `PendingReview`; worklog
- [x] Published on 2026-12-22 at Nour's request

## Improvements: limits against abuse — Completed (D-72)
**Decision:** D-72. No migration, no packages.
- [x] Body at most 256 KB; a bigger one is a 413 (was about 30 MB)
- [x] Rate limits: register + login, joining a party, everything else; 429 with `Retry-After`, Arabic message in the client
- [x] Wrong passwords sent at once are all counted (D-36)
- [x] Tests first: `AbuseLimitsTests` (10); `dotnet test`, build, lint; worklog
- [x] 5 wrong passwords stop that address, not the account's owner; the account locks after 50 (D-73, tests first)

## Improvements: limits that hold when requests come at once — Completed (D-74)
**Decision:** D-74. Migration `OneOpenPartyPerHost` (one index), applied to dev. No packages.
- [x] A failed save is repeated only when someone else changed the data; any other error fails at once
- [x] One open party per host: unique filtered index
- [x] Cart (30) and methods waiting for review (3): counted and added while holding the user's row
- [x] Tests first; `dotnet test`; worklog

## Improvements: tokens that can be cancelled — Completed (D-75)
**Decision:** D-75. No migration, no packages. Everyone logs in again once after it is deployed.
- [x] Every request with a user token checks the account's stamp; a changed stamp or a deleted account is a 401
- [x] "Log out of all devices" in the settings
- [x] Admin tokens last 2 hours; user tokens stay 7 days
- [x] The party hub accepts only its own one-minute token
- [x] Tests first; `dotnet test`, build, lint; checked in the browser; worklog

## Improvements: the host keeps the party in order — Completed (D-77)
**Decision:** D-77. Migration `PartyJoinLock` (one column), applied to the dev database. No packages.
- [x] The host removes someone, with their picks; their open page goes back to the join page
- [x] The host locks joining and unlocks it; everyone inside stays (removed later, D-80)
- [x] "مين في اللمّة" on the party page; guests are marked "ضيف" wherever a name is shown
- [x] A guest cannot take the name of anyone in the party; names with invisible characters are refused
- [x] Removing while others add or remove picks gives no deadlock
- [x] Tests first; `dotnet test`, build, lint; checked in the browser on phone and laptop sizes; worklog

---

## Improvements: change password — Completed (D-78)
**Decision:** D-78. No migration, no packages.
- [x] `POST /api/auth/change-password`: the current password, then the new one; every other device is logged out, this one stays in
- [x] Wrong current passwords count together with wrong logins (D-73)
- [x] The form in the settings asks for the new password twice
- [x] Tests first; `dotnet test`, build, lint; checked in the browser on phone and laptop sizes; worklog

---

## Improvements: faster ingredient list — Completed
No new decision, migration or package: the answer is the same.
- [x] The uses of every ingredient are counted once with a `GROUP BY`, not again for each ingredient
- [x] A test for the order (most used first, counting what counts as it); old and new answers compared; `dotnet test`; worklog

---

## Improvements: refused passwords — Completed (D-79)
**Decision:** D-79. No migration, no packages.
- [x] A refused login takes about the same time with and without an account
- [x] One warning in the log for every refused password: the reason, the address, the account's id
- [x] Tests first; measured before and after; `dotnet test`; worklog

---

## Improvements: browse inside the party, no lock — Completed (D-80, D-81)
From Nour's demo. Migration `DropPartyJoinLock` (one column). No packages.
- [x] Locking is gone: buttons, endpoints, column. A removed person can come back with the link (`Remove_TheyCanComeBackWithTheLink`)
- [x] Everyone in the party, guests too, opens the dishes with every filter, adds from the list or from the dish page, and takes their pick back
- [x] Someone removed while browsing goes to the join page and reads why; a closed party shows its result
- [x] `dotnet test`, build, lint; checked in the browser at 360 px and laptop size; worklog

---

## Improvements: a fridge for each person — Completed (D-82)
From Nour's demo. Migration `FridgeItems` (one table). No packages.
- [x] Tests first: `FridgeTests` (12) and 4 rows in `GuestIsolationTests`
- [x] With an account the fridge is saved in the account; without one it stays in the browser; the two never mix
- [x] Two accounts and a visitor in the same browser each see only their own, checked in the browser
- [x] A fridge that cannot be loaded shows the error, not an empty fridge
- [x] `dotnet test`, build, lint; worklog
- [x] D-83: a visitor's fridge lasts for the open tab only and is emptied by a login; the old shared one is deleted; the address never holds the ingredients

---

## Improvements: the dish list loads while scrolling — Completed (D-84)
From Nour's demo. Client only. No packages.
- [x] 9 dishes, then the next 9 near the end of the scroll; a failed page keeps the dishes and can be tried again
- [x] Back from a dish shows the same dishes at the same place; a new page starts at its top
- [x] Build, lint, browser (360 px and wide); worklog

---

## Improvements: a better "pick for me" — Completed (D-85)
From Nour's demo. No migration, no packages.
- [x] Tests first: `PickCalculatorTests` (18 cases), 4 new API tests; `Pick_ReturnsOneOfTop5` replaced, its rule is gone
- [x] 50% from what the fridge has most of, 30% liked, 20% never tried; an empty group gives its share to the others
- [x] The fridge saved in the account counts, also from the home page
- [x] Pressing again gives another dish
- [x] `dotnet test`, build, lint, browser; worklog

---

## Improvements: smaller photos in the lists — Completed (D-92)
From Nour's question about caching. Client only. No packages.
- [x] `photoSize.ts`: the small copy of a Flickr, Wikimedia or TheMealDB link; any other link stays
- [x] `DishImage` takes `size="card"` in the small places; a failed small copy falls back to the full photo, then the letter
- [x] `decoding="async"` everywhere; the dish page photo loads first (`fetchpriority="high"`, not lazy)
- [x] Build, lint, browser; worklog

---

## Improvements: one Watch per hub connection — Completed (D-94)
**Spec:** D-94. No migration.
- [x] Tests first (`PartyHubTests`): `Hub_SecondWatch_IsRefused_AndTheFirstStillWorks`, `Hub_WatchAfterAFailedOne_IsRefused`; `Hub_RemovedGuest_IsToldAndCannotWatchAgain` now reconnects
- [x] `Watch` refuses a second call on the same connection, before the query
- [x] `dotnet test` all green (673: 156 Domain + 517 Api)
- [x] Commit: `feat(party): one Watch per hub connection (D-94)`

## Improvements: a rejected decided dish is hidden — Completed (D-95)
**Spec:** D-95. No migration.
- [x] Test (written with the fix, then checked to fail without it) (`PartyDecideTests.Decide_DishRejectedAfterwards_IsHiddenFromTheDecidedParty`)
- [x] `PartyService.GetAsync` reads the decided dish with `Status == Published`, like the cart
- [x] `dotnet test` all green (674: 156 Domain + 518 Api)
- [x] Commit: `fix(party): hide a rejected dish from the decided party (D-95)`

## Improvements: HTTPS behind a proxy — Completed (D-96)
**Spec:** D-96. No migration.
- [x] Tests first (`BehindProxyTests`): separate counts behind the proxy, headers from anyone else ignored, redirect, HSTS, `/health`
- [x] `BehindProxy.cs`: forwarded headers from the proxy only, HSTS, redirect except `/health`
- [x] `dotnet test` all green (682: 156 Domain + 526 Api), and checked on a real server in Production mode
- [x] Commit: `feat(api): https and visitor addresses behind a proxy (D-96)`

## Improvements: undo keeps the cart's limit — Completed (D-97)
**Spec:** D-97. No migration.
- [x] Tests first (`MealTests`): `Undo_CartFilledAgain_StopsAtTheLimit_NewestFirst`, `Undo_WhileAdding_StopsAtTheLimit`
- [x] `MealService.UndoAsync` restores up to the limit, under the lock per user
- [x] `dotnet test` all green (684: 156 Domain + 528 Api)
- [x] Commit: `fix(cart): undo keeps the cart's limit (D-97)`

## Improvements: logging out deletes the guest tokens — Completed (D-98)
**Spec:** D-98. Client only, no packages.
- [x] `forgetAllGuestTokens` in `party.ts`, called by `logout` in `AuthProvider`
- [x] Build and lint pass; checked in the browser: guest joins, wrong login keeps the token, logout deletes it, the link shows the join page
- [x] Commit: `fix(client): logging out deletes the guest tokens (D-98)`

## Improvements: the server closes a party connection itself — Completed (D-99)
**Spec:** D-99. No migration, no packages.
- [x] Tests first (`PartyHubTests`): removed guest told then disconnected, removed user keeps their other party, a cancelled account is disconnected and others are not, an old hub token cannot watch
- [x] `PartyConnections` (who watches what, in memory), closing on remove, logout from all devices and password change
- [x] The hub token carries the stamp, and `Watch` compares it
- [x] `dotnet test` all green (689: 156 Domain + 533 Api), and checked in the browser over a WebSocket
- [x] Commit: `feat(party): close live connections of removed people and cancelled accounts (D-99)`

## Improvements: dish photos from known hosts only — Completed (D-100)
**Spec:** D-100. No migration, no packages.
- [x] Tests first (`PhotoUrlTests`, `AdminDishesTests`, `ImportTests`): other hosts, look-alike hosts and http are refused
- [x] `PhotoUrl` used by the admin form and the import; the form names the sites
- [x] A test keeps the photos of our own recipes on these hosts
- [x] `dotnet test` all green (707: 171 Domain + 536 Api), `npm run build` and `npm run lint` pass
- [x] Commit: `feat(catalog): accept dish photos from known hosts only (D-100)`

## Improvements: requests are counted before the login is checked — Completed (D-101)
**Spec:** D-101. No migration, no packages.
- [x] Tests first (`AbuseLimitsTests`): over the limit asks no database, a cancelled token is limited without using up its owner's count, forged tokens count by address
- [x] `RequestOwner` finds the person from the token's signature; the limiter runs before authentication
- [x] Guests and hub connections on one address still have their own counts; a broken token is a 401
- [x] `dotnet test` all green (720: 171 Domain + 549 Api)
- [x] Commit: `feat(api): count requests before the login is checked (D-101)`

# Phase 5: Deployment — In Progress (D-63: its own phase; the host is chosen when it starts)

### Free hosts for the API and the database, read on 2026-12-22 (the hosts' own pages, except where it says so)
| | MonsterASP.NET Free | Azure for Students (App Service F1 + Azure SQL free) | Render Free + Neon Free |
|---|---|---|---|
| Card | no | no, but only full-time university students, 18 or older, with a university email; renewed every year | Neon no (from a search result); Render does not say one is needed |
| Database | SQL Server 2025, 1 GB | SQL Server, 32 GB, 100,000 vCore seconds a month | PostgreSQL, 1 GB: new migrations, and the locks and error codes in `AppDbContext` rewritten |
| WebSockets | no fixed limit | 5 at a time; the Android app has no other way to connect | yes |
| Sleeps after | 3 hours without a request | no Always On; the database after 15 minutes | 15 minutes, about a minute to wake |
| Limits | 256 MB memory (past it the app restarts); traffic "limited", no number | 60 CPU minutes and 165 MB out a day, then stopped until midnight UTC | 512 MB, 0.1 CPU, 5 GB out a month |
| HTTPS | by a support ticket after the first upload; the price table says it is not included | automatic; the page does not name the free plan | automatic; the page does not name the free plan |
| Backups | none | 32 GB of backup storage | Neon: back to any point in the last 6 hours |
| Risk | the terms say testing and learning only, no production or commercial use; it can be changed, stopped or deleted without notice, and the subdomain can be taken back. A search result says Google once blocked `runasp.net`, another that some providers in the UAE do not open it; the cause and today's state are not verified | ends when the student status ends | the database change; the slow first visit |

Left out: Azure's normal free account (asks for a card, D-64) and Somee (a 30 MB database, and an ad on every page).
The API uses about 150 MB on this computer (74 MB private), measured once with one visitor.

The website is static files (1.4 MB). Proposed: Cloudflare (Pages, or Workers Static Assets, which its docs advise for new sites): it can send the headers of D-92, and Pages opens `index.html` for `/party/{code}`. Not found on the pages read: whether signing up asks for a card. Alternative: the API serves the website from its own address (one account less, but the website sleeps and falls with the API).

- [x] The host: a trial of MonsterASP.NET for the API and the database, Cloudflare Pages for the website (D-106, chosen by Nour 2026-12-22). If the trial fails: Render + Neon

**Rules for this phase:** Nour makes the accounts and types every password and secret into the hosts' own pages. No secret in the repo, in a command that stays in the history, or in the chat. If a host asks for a card: stop.

### Task 5.1: The API and the website ready for the hosts — Completed
**Files:** `src/Aklena.Api/{Program.cs,Aklena.Api.csproj}`, `tests/Aklena.Api.Tests/AbuseLimitsTests.cs`, `client/public/_headers`
- [x] Test first: `Body_LimitOnIis_IsTheSame` (D-72). On IIS the Kestrel limit is not used, so without this it is about 30 MB
- [x] Less memory: workstation garbage collection, since the host stops the app at 256 MB
- [x] Cache headers for our own files (D-92): `Cache-Control: public, max-age=31536000, immutable` for the built files in `assets/` (their names carry a hash), `no-cache` for everything else, so a new version shows at once
- [x] Rehearsal on IIS Express with a Release build and the test database: starts, body limit, a party over WebSockets, memory (68 MB private)

### Added: security headers and allowed host names (D-107)
- [x] Tests first (`SecurityHeadersTests`): every answer has the headers, also a 401, a 404 and a 500; only the names in `AllowedHosts` are answered
- [x] The website's policy in `_headers`; the build writes the API's address into it
- [x] The built website checked in the browser with its real headers: photos, fonts, video, login, live party
- [x] `dotnet test` all green (738: 171 Domain + 567 Api), `npm run build` and `npm run lint` pass
- [x] Commit: `feat: security headers and allowed host names (D-107)`

### Task 5.2: Accounts and an empty site (Nour) — In Progress
- [x] MonsterASP.NET: account, the website `aklena.tryasp.net`, a SQL Server 2025 database, and one small page that opens over http (2026-12-22)
- [x] HTTPS on it, a few minutes after support answered the ticket (2026-12-22): Let's Encrypt, one certificate for all of `*.tryasp.net`. Plain http is not redirected by the host; the API does it. It comes before the API: until it works, the API would send every visitor to an https address that does not answer (D-96)
- [x] Cloudflare: account, no card asked for
- [ ] The address is clean in Google's Safe Browsing report and opens on a phone's mobile data. (2026-12-22: `runasp.net` and `tryasp.net` both show "No unsafe content found"; our own address is checked when it exists)

### Task 5.3: Database and API online — In Progress
- [x] What goes into the public database: the dishes, ingredients and countries only (D-108)
- [x] Two scripts, kept out of git in `deploy.local/`: `1-tables.sql` from `dotnet ef migrations script --idempotent`, and `2-dishes.sql` with the data. Tried on an empty test database: every row is the same as in the dev database
- [x] Both scripts run on the host's database, by Nour
- [x] Settings on the host, typed by Nour: `ConnectionStrings__Default`, `Jwt__Key` (a new one, not the dev key), `Admin__Email`, `Admin__Password`, `Cors__Origins__0`, `AllowedHosts` (the API's name without `https://`, like `aklena.example`; without it every request gets a 400, D-107)
- [x] Upload the Release build. `/health` answers over https, http goes to https without a loop (<https://aklena.tryasp.net/health>)
- [ ] `Proxy:Networks` (D-96): the host says there is no proxy, so it stays empty. Checked by two visitors on two networks getting separate counts (D-72)
- [ ] Where the log is and for how long: refused passwords are written there, with the address they came from (D-79). The host's page says 7 days for the event log

### Task 5.4: Website online, and the trial decided — In Progress
- [x] Build with `VITE_API_URL` = the API's https address; upload the folder to Cloudflare Pages: <https://aklena.pages.dev>. The dashboard no longer shows Pages among its choices, so it goes up with `npx wrangler pages deploy`
- [x] `/party/{code}` opens directly; `/.well-known/assetlinks.json` is served as JSON (a test file, not the real one); the cache headers and the policy of D-107 are there, and the browser's console shows nothing blocked
- [ ] A live party from two phones on mobile data and one computer, ended in < 5 min: also closes Phase 4
- [ ] Memory after the party, and the first visit after more than 3 hours of quiet: it must take well under the app's 45 seconds (D-109)
- [ ] Nour decides: stay, or move to Render + Neon
- [ ] **Needs Decision, before Task 6.13:** MonsterASP.NET does not promise an address that never changes. If it goes, everyone needs a new APK

### Task 5.5: Backups and the way to update
- [ ] The free plan has no backups: a way to copy the database to Nour's computer, and one real restore to prove it
- [ ] The steps to publish a new version, in the README. Then Tasks 6.13 and 6.14

---

# Phase 6: Android app — In Progress (design approved and started by Nour 2026-12-22, before Phase 5: D-104)

**Goal:** an Android app, installed from an APK, that does everything a user does on the web, on the same API and account.
**Architecture:** a new React Native client in `mobile/`, next to `client/`. It copies the web's types, texts and small helpers, adapts its API client and providers, and has its own screens. One new API endpoint.
**Tech:** Expo (latest stable SDK on the day it starts, never a beta) with Expo Router and TypeScript, `@microsoft/signalr`, `jest-expo`; JDK 17 and Android SDK 37.0 (installed on Nour's computer 2026-12-22).
**Spec:** `06-mobile-app.md`, D-102, D-103. Behavior that the spec does not mention follows the web page of the same name.

### Constraints (Phase 6)
- Arabic, right to left, whatever the phone's language. Colors of `client/src/styles/base.css`, fonts Lalezar and IBM Plex Sans Arabic.
- Packages: the list in `06-mobile-app.md` §6, the two fonts from `@expo-google-fonts`, and what the Expo template brings. Another package = ask Nour first.
- No secret in the app or the repo. Tokens only in `expo-secure-store`. The release APK accepts `https` addresses only.
- During development: phone on the USB cable, `adb reverse tcp:5095 tcp:5095`, API on `http://localhost:5095`. The API is never opened to the network for this.
- `mobile/android/` is generated by Expo and stays out of git; every native setting goes in `app.config.ts`.
- Checks for every task: `npm test`, `npx tsc --noEmit`, `npm run lint` in `mobile/` clean, then the task's list on a phone. The web client and its build stay unchanged, except where a task names it.

### Review focus (Phase 6)
1. The renewed token arrives after the user logged out or changed the password → it is thrown away, never saved → Task 6.4 `renew_answerAfterLogout_isDropped`
2. Another person logs in on the same phone → nothing of the first one is shown (list, cart count, fridge, last picks, guest tokens) → Tasks 6.4, 6.5, 6.7
3. The phone sleeps during a party and wakes after the decision → the screen shows the decision without a touch → Task 6.11
4. A party link opens the closed app of someone who is logged out → after the login they are in that party, not on the home screen → Task 6.13
5. Two quick taps on "هناكله" or "هناكل ده" → one request → Tasks 6.9, 6.11

### File structure (new)
```
mobile/
  app.config.ts                name, id io.github.nour5080.aklena, forced RTL, links, addresses
  src/app/                     one file per screen (Expo Router); (tabs)/ holds the five tabs
  src/shared/                  copies from client/src: types, labels, youtube, photoSize, needs, errors
  src/api/{config,client,useApi}.ts
  src/auth/{session,AuthContext,AuthProvider,renew}.ts(x)
  src/cart/  src/fridge/  src/dishes/  src/party/      state and pure rules of each part
  src/components/              Plate, Button, Field, Message, EmptyState, ConfirmDialog, Chip, …
  src/theme.ts                 colors, fonts, sizes
  scripts/build-release.ps1
```
Tests sit next to the code (`session.test.ts`). Screens have no logic worth a unit test: it goes into the folders above.

### Task 6.1: Prove it, or stop
**Files:** `mobile/` (Expo template), `mobile/app.config.ts`, `mobile/src/app/index.tsx` (a check screen, deleted in 6.3), `.gitignore` (`mobile/android/`, `mobile/ios/`, `mobile/.expo/`)
- [x] Create the project with the stable SDK, forced RTL (`expo-localization`, `forcesRTL`), both fonts. Run it with `npx expo run:android --device`. Write down how long the first build took and its size on disk.
- [x] The check screen shows a pass or fail for each line of `06-mobile-app.md` §8: an Arabic sentence with both fonts; login; one party, where a pick made from the web appears without a touch; `youtubeId` and `cardPhoto` on one link of each kind, compared with the web's answers; `URLSearchParams` `set`, `delete`, `append`; `atob`; one photo from each of the hosts of D-100.
- [x] Also check: does plain `http` to `localhost` work in the development build without `expo-build-properties`?
- [x] Fallbacks only as §8 says. **A line that fails with no fallback: stop and ask Nour.**
- [x] Report the results to Nour before 6.2 → Commit: `feat(mobile): project and first checks`

### Task 6.2: Renew the login (API)
**Files:** `src/Aklena.Api/Controllers/AuthController.cs`, `tests/Aklena.Api.Tests/RenewTokenTests.cs`
**Produces:** `POST /api/auth/renew`, no body → 200 `LoginResponse(AccessToken, ExpiresAtUtc)`; 401; 403 for an admin
- [x] Tests first: `Renew_User_ReturnsAWorkingTokenFor7Days` · `Renew_OldTokenStillWorks` (two requests at once must not log anyone out) · `Renew_Visitor_Returns401` · `Renew_PartyGuest_Returns401` (done as a row of `GuestToken_RejectedByUserEndpoints`) · `Renew_ExpiredToken_Returns401` · `Renew_AfterLogoutEverywhere_Returns401` · `Renew_Admin_Returns403` · `Renew_AccountBecameAdmin_Returns403` (the role is read from the account, not the token) · `Renew_StampChangesAfterTheTokenCheck_Returns401` (the test changes the stamp in `OnTokenValidated`, after the normal check)
- [x] `[HttpPost("renew")] [Authorize] public async Task<ActionResult<LoginResponse>> Renew()`: load the account; gone, or `JwtTokenService.HashOf(user.SecurityStamp)` differs from the token's `StampClaim` → `Unauthorized()`; admin → `Forbid()`; otherwise `StartSessionAsync(user)`. The limit stays the controller's `AuthPolicy`.
- [x] `dotnet test` all green; README's API overview → Commit: `feat(auth): renew a user's token (D-103)`

### Task 6.3: Base look, tabs, shared code
**Files:** `src/shared/*`, `src/theme.ts`, `src/components/{Plate,Button,Field,Message,EmptyState,ConfirmDialog,Chip,Icon}.tsx`, `src/app/_layout.tsx`, `src/app/(tabs)/_layout.tsx`, `assets/` (the `-tall` cloths, `plate`, `tray`)
**Produces:** `Plate({ url, name, size: 'card' | 'full' })` · `ConfirmDialog({ title, text, safeLabel, actLabel, onClose, onAct })` · `needsOf`, `cardPhoto`, `youtubeId`, `errorMessage`, `ApiError` with the web's signatures
- [x] Copy the shared files; the first line of each names its original in `client/src`.
- [x] Tests first: `cardPhoto` for Flickr, a Wikimedia thumb, a Wikimedia original, TheMealDB, another host (unchanged), not a link (unchanged) · `youtubeId` for `youtu.be`, `watch`, `shorts`, another site (null) · `needsOf` leaves out staples and repeats · `errorMessage` for 0, 401, 429 and an unknown status
- [x] `Plate` tries the small photo, then the full one, then shows the first letter (D-92). `ConfirmDialog` puts the safe button first and closes with Android's back button.
- [x] Five tabs as in §5.1: الرئيسية، الأطباق، اللمّة، السلة، حسابي. Empty screens for now.
- [x] Phone: 360 dp wide, Android's largest font: no text is cut or covered (done on an emulator, so the phone's settings stay as they are) → Commit: `feat(mobile): look and navigation`

### Task 6.4: API client, session, accounts
**Files:** `src/api/{config,client,useApi}.ts`, `src/auth/*`, `src/app/{login,register}.tsx`, `src/app/(tabs)/account/{index,settings}.tsx`
**Produces:**
- `api<T>(path, options): Promise<T>` with the web's options and rules · `useApi<T>(path)`
- `session.ts`: `getToken()`, `saveToken(token)`, `clearToken()`, `readRole()`, `readUserId()`, `readExpiry()`, `shouldRenew(now: number): boolean`
- `renew(): Promise<void>` · `useAuth(): { role, userId, login, changePassword, logout }`
- `apiUrl`, `webUrl` from `EXPO_PUBLIC_API_URL`, `EXPO_PUBLIC_WEB_URL`
- [x] Tests first, client: `api_sendsTheSessionToken` · `api_noConnection_isStatus0` · `api_401_withTheSessionToken_logsOut` · `api_401_withAGivenToken_doesNotLogOut` · `api_401_forAnOlderToken_doesNotLogOut` · `api_204_returnsUndefined`
- [x] Tests first, session: `shouldRenew` is false under 24 hours since `iat`, true after, false for `Admin`, false when expired or without a token
- [x] Tests first, renew: `renew_savesTheNewToken` · `renew_answerAfterLogout_isDropped` · `renew_answerAfterPasswordChange_isDropped` (save only if `getToken()` is still the token that was sent) · `renew_noConnection_keepsTheOldToken` · `renew_429_keepsTheOldToken`
- [x] Test first, config: a release build with an `http://` address fails to start with a clear message
- [x] The app calls `renew` at start and each time it comes to the front, when `shouldRenew`. Logging out clears the token and everything kept in memory; Task 6.10 adds the guest tokens to it.
- [x] Login, register, settings (cooldown, password, "اخرج من كل الأجهزة"), as on the web, with the version number at the bottom. A screen that needs an account opens the login and comes back to where the person was.
- [x] Phone: log in, close the app fully, open it: still in. "اخرج من كل الأجهزة" on the web: the app asks for a login on the next request → Commit: `feat(mobile): accounts and session`

### Task 6.5: Dish list
**Files:** `src/dishes/{filters,pages,useDishPages}.ts`, `src/components/{Cloth,DishCard,DishList,FilterSheet}.tsx`, `src/app/(tabs)/dishes/index.tsx`
**Produces:** `type Filters = { search, region, cuisineId, maxMinutes, effort, meal: string; fridge: boolean }` · `dishQuery(filters: Filters, fridgeIds: number[]): string` · `useDishPages(query, userId)` with the web's result · `DishList({ onOpen, party? })`, reused in 6.12
- [x] Tests first: `dishQuery` leaves out empty filters, sends `have` only when `fridge` is on and ids exist, encodes Arabic · `addPage` drops a dish that came twice · a different `userId` starts with an empty list
- [x] 9 at a time, the next 9 near the end; pull down to load again; a failed next page keeps the dishes on the screen with "جرّب تاني"
- [x] Phone: filter, scroll to the third page, open a dish, go back: same place → Commit: `feat(mobile): dish list`

### Task 6.6: Dish page
**Files:** `src/app/dishes/[id].tsx`, `src/cart/CartProvider.tsx`, `src/components/{TasteButtons,Ingredients,Steps,PreparationMethods,PhotoCredit}.tsx`, `src/openLink.ts`
**Produces:** `useCart(): { ids, refresh }` (count on the tab) · `openLink(url: string): Promise<void>`
- [x] Tests first: `openLink` opens `https` only · `videoLink(url)` gives `https://www.youtube.com/watch?v={id}`, or null when there is no id
- [x] Everything on the web's dish page: photo and credit, facts, ingredients with "عندي" / "ناقصك", steps, video button, like, dislike, cart, preparation methods (read, send, delete own)
- [x] Phone: long name; no photo; only English steps (left to right); a dish that is not published (404 text) → Commit: `feat(mobile): dish page`

### Task 6.7: Fridge
**Files:** `src/fridge/{FridgeProvider.tsx,fridgeContext.ts}`, `src/app/(tabs)/dishes/fridge.tsx`
**Produces:** `useFridge()` with the web's `FridgeInfo`
- [x] Tests first: a visitor's ids are gone after a login and are not sent to the account · another user never sees the first one's ids · two quick adds both reach the server, in order · a failed save loads the real list and keeps the error
- [x] Search, suggestions, add, remove, empty; 50 at most
- [x] Phone: add on the app, see it on the web → Commit: `feat(mobile): fridge`

### Task 6.8: Home
**Files:** `src/dishes/{pickDish,wheel}.ts`, `src/components/Wheel.tsx`, `src/app/(tabs)/index.tsx`
**Produces:** `pickDish(who, filters?, showing?)` as on the web · `placeOnWheel(dishes, pick, turn): { dishes, turn }`
- [x] Tests first: `placeOnWheel` turns to a dish that is there; puts a new one in the place furthest from the top; works with 1 and 2 dishes · `pickDish` remembers 5, and forgets them for another person
- [x] The tray turns with the arrows, a tap and a swipe; "اختارلي" spins it. In right to left, a swipe moves the plates with the finger.
- [x] Phone: "remove animations" on → it jumps to the answer; 1 and 2 published dishes (these two on the emulator, so the settings of the phone stay as they are; the rest on the phone) → Commit: `feat(mobile): home tray`

### Task 6.9: Cart, shopping list, history
**Files:** `src/cart/undo.ts`, `src/components/{ShoppingList,UndoBar}.tsx`, `src/useAction.ts`, `src/app/(tabs)/cart.tsx`, `src/app/(tabs)/account/history.tsx`
**Produces:** `secondsLeft(deadline: number, now: number): number` · `useAction()`: `{ busy, error, run(request, texts?) }`, which ignores a second call while one is running
- [x] Tests first: `secondsLeft` at 30, 0.2 and −5 seconds → 30, 1, 0 · `run_twiceAtOnce_sendsOneRequest` (`useAction` and this test are done since Task 6.4)
- [x] Remove, "هناكله", undo, the shopping list with "الناقص بس"; history by pages
- [x] Phone: eat, leave the app for 10 seconds, come back: about 20 seconds left, and undo works → Commit: `feat(mobile): cart and history`

### Task 6.10: Start and join a party
**Files:** `src/party/{link,guestTokens}.ts`, `src/app/(tabs)/party.tsx`, `src/app/party/[code]/index.tsx`, `src/components/JoinParty.tsx`
**Produces:** `partyCodeFrom(text: string): string | null` · `partyLink(code: string): string` · `getGuestToken`, `saveGuestToken`, `forgetGuestToken`, `forgetAllGuestTokens`
- [x] Tests first, link: our own link → its code · a whole WhatsApp message with the link inside → its code · a code alone → the code · another site with `/party/…` → null · `http://` → null · 21 or 23 characters → null
- [x] Tests first, tokens: an expired one is null and deleted · `forgetAllGuestTokens` deletes every one, and logging out calls it (secure storage cannot list its keys, so the codes are kept in one more entry)
- [x] Start a party; paste a link; join as a user with one tap or as a guest with a name; texts for full, closed, name taken and not found, as on the web
- [x] Phone: join a party started on the web, as a user and as a guest → Commit: `feat(mobile): start and join a party`

### Task 6.11: Party room, live
**Files:** `src/party/{usePartyHub,usePartyState}.ts`, `src/components/{PartyRoom,PartyTray,Decided}.tsx`
**Produces:** `usePartyState(code)` with the web's result
- [x] Tests first (with a fake connection): `Watch` is called once per connection (D-94) · each connection asks for a new hub token · coming to the front opens a new connection and reloads the party · leaving the screen stops the connection
- [x] The room as on the web: dishes by votes, who picked what, "وأنا كمان", remove own pick, people with "ضيف", and for the host "هناكل ده", "شيل", "خلّص اللمّة", each with a confirm dialog and `useAction`
- [x] Phone and web together: a pick on one shows on the other; phone locked during the decision, then opened: it shows the decision; the host removes the phone's user: it says so → Commit: `feat(mobile): party room`

### Task 6.12: Dishes inside a party
**Files:** `src/party/partyPick.ts`, `src/app/party/[code]/dishes/{index,[id]}.tsx`
- [x] The list of 6.5 and the page of 6.6 with the pick button and the bar back to the party (D-81); a guest sees no account buttons
- [x] Phone, as a guest: filter, pick two dishes, take one back, return: the room is right → Commit: `feat(mobile): dishes inside a party`

### Task 6.12b: Review before the release — Completed
- [x] The whole app read for bugs, security and release settings; what was found is fixed (D-109, worklog of 2026-12-23)
- [x] Tried on the emulator against the test database, through a proxy that is slow, silent, or stops halfway

### Task 6.13: Release build, share and open party links (needs the addresses of Phase 5)
**Files:** `mobile/scripts/build-release.ps1`, `mobile/app.config.ts` (`intentFilters` for `/party` on the website's host, `autoVerify`), `client/public/.well-known/assetlinks.json`, `src/party/link.ts`, the login screen
- [ ] The release keystore is made here, by Nour, outside the repo, with a second copy somewhere else. Its SHA-256 goes in `assetlinks.json`. Android opens our links only in a build signed with this key, so the phone check below uses a release build.
- [x] The build script asks for the keystore password without showing or saving it, builds with the https addresses, and prints the APK's path and SHA-256. It always makes the JavaScript bundle again and checks that our address is in it: Gradle does not notice when only the addresses changed. The signing settings come from a config plugin or the script, because `prebuild --clean` makes `android/` again. Done 2026-12-23: the script signs the APK itself, after the build.
- [ ] Share sheet and copy button, both with `partyLink(code)`
- [ ] Test first: `returnTo` after a login accepts only a path inside the app
- [ ] Phone: link from WhatsApp with the app closed, logged in → the party; logged out → join as a guest, or log in → the same party; app not installed → the website → Commit: `feat(mobile): party links open the app`

### Task 6.14: Phase close
**Files:** `mobile/README.md`, `README.md`, docs
- [ ] Check the APK: `apksigner verify --print-certs` shows our certificate, not "Android Debug"; plain http is refused; no token or password in `adb logcat` during login and a party.
- [ ] Installing a second build over the first keeps the login.
- [ ] Check again: Android's developer verification (`06-mobile-app.md` §12).
- [ ] The full story, on two phones and a browser: a home member installs the APK, logs in, eats a dish from the cart, starts a party with another app user and a browser guest, decides; the meal is in both users' history and the guest has none.
- [ ] `dotnet test`, `npm test`, builds and lint of both clients green; worklog and checkboxes → demo to Nour → Commit: `docs: phase 6 ready for the demo`

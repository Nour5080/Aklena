# Aklena — Design

**Status:** Approved (2026-12-11) · **Owner:** Nour (final say on architecture, scope, tech)

> Read order: `01-business-requirements.md` → this file → `03-decisions.md` → `02-checklist.md` → latest `04-worklog.md` entry.

## 1. Intent
Daily household question: "what do we eat today?" — debate, repetition, forgotten dishes. Aklena = dish catalog ranked per user by taste + time since last eaten, a cart ("we'll eat it") to commit a choice, and a party mode where the household picks together and the host decides.

Purpose: portfolio project showing real backend work + real use at Nour's home. May open to public later, Egypt only.

## 2. Goals / Non-goals / Anti-goals
**Goals:** find a fitting dish fast · forgotten dishes resurface · household decides together without friction.
**Non-goals (now):** payments, an iPhone app (Android: `06-mobile-app.md`, D-102), languages beyond AR/EN, countries beyond Egypt, scale infra (microservices, caching, multi-server).
**Anti-goals (failure even if it works):**
- same 5 dishes always on top
- app forces a choice — it suggests; user/host decides
- guest forced to create an account to join a party
- unreviewed user content visible publicly

## 3. Constraints
- Scale-ready design (stateless API, clear boundaries), no scale build now.
- AR + EN only, two columns per text (`NameAr`/`NameEn`). UI Arabic (RTL) first, English later.
- API independent of client type (the web client, and the Android app of Phase 6).
- React is new to Nour: simple UI first; learning must not stall backend.

## 4. Features
### 4.1 Catalog (hybrid)
- Import from TheMealDB by area → `PendingReview` → Nour adds Arabic name/edits → `Published` or `Rejected`. Missing dishes (Egyptian home food) added by admin directly.
- Dish page: names, cuisine/country, instructions, YouTube video, image, prep time, effort (quick/normal/feast), ingredients (phase 3).
- Cuisine = country, belongs to a Region (Asian, Middle Eastern, …). Filter by region or country.
- Search AR/EN, normalized (ة/ه, أ/إ/آ/ا, ى/ي, diacritics ignored).

### 4.2 Other preparation methods
Registered user adds own method under an existing dish; shown to all with author name; published only after admin approval. Later (if public): report button + trusted users auto-publish. Written in author's language (no AR/EN pair).

### 4.3 Ranking (core)
Signals per user:
1. Explicit like / dislike buttons (removable → neutral).
2. Times eaten (from "we'll eat it").
3. Interest: added to cart or picked in a party, even if not chosen.
4. Recency: after eating, dish drops, then rises back gradually over a per-user cooldown (default 7 days, adjustable).

```
score = preference(like, timesEaten, interest) × recencyFactor(daysSinceLastEaten, cooldownDays)
recencyFactor ≈ 0 on the day eaten → 1 after cooldown
```
New dish for the user (no reaction, never eaten) = neutral score. Logic lives in `Domain`, unit-tested. Weights tuned in phase 2.

### 4.4 Browse & filters
Region/country · "what's in my fridge" (ingredients → makeable dishes, ranked by % available) · time/effort · "pick for me" (random: 50% fridge, 30% liked, 20% new; D-85).

### 4.5 Shopping list
Dish ingredients; only missing ones if user entered what they have.

### 4.6 Cart — "we'll eat it"
Like an e-commerce cart: collect dishes that caught your eye → pick one → "we'll eat it" instead of checkout → logs to history (date, count), starts cooldown, cart clears, short undo window (30 s). It records intent to eat — acceptable for ranking.

### 4.7 Party = shared cart
Host (registered) opens party → shares link. Participants: registered users, or guests with name only (temporary token scoped to that party, no history). Everyone adds to one shared cart, counts per dish update real-time. Host alone presses "we'll eat it", any dish, not necessarily top. Logged to every registered participant's history; their picks add interest. Party closes on decision or after 3 h inactivity.

## 5. Approaches considered (backend)
| Approach | Pro | Con |
|---|---|---|
| Simple layered monolith | fastest start | logic leaks to controllers; ranking hard to test |
| **Light Clean Architecture ✅** | ranking isolated + testable; external deps outside core; Nour knows it | more files, slower start |
| Modular monolith | best for scale | overengineering for zero users |

Chosen: light Clean Architecture — `Domain` (entities + ranking), `Application` (use cases, DTOs, interfaces), `Infrastructure` (EF Core, TheMealDB, SignalR), `Api` (controllers, auth, validation). No MediatR/CQRS/repository-over-EF unless a real need appears. Microservices rejected.

## 6. Tech
.NET 10 ASP.NET Core Web API · EF Core + SQL Server · ASP.NET Core Identity + JWT · SignalR · xUnit · React + TypeScript + Vite · TheMealDB.

## 7. API rules
Correct status codes (201/204/400/401/403/404/409/502) · DTOs only, never entities · validation on all input · ProblemDetails errors · admin endpoints role-protected · video URLs YouTube only (https; `youtube.com`, `www.youtube.com`, `m.youtube.com`, `youtu.be`) · guest can't reach anything outside its party.

## 8. Left to the builder
Exact table layout beyond what the checklist pins, initial ranking weights, UI look (keep simple).

# Aklena (أكلنا) — Business & Requirements

> Read order: this file → `00-design.md` → `03-decisions.md` → `02-checklist.md` → latest `04-worklog.md` entry.

## 1. Problem
Every day in Egyptian homes: "what do we eat today?" → time lost, same dishes repeated, good dishes forgotten, no easy way to combine everyone's opinion.

## 2. Solution
Web app: dish catalog ranked per user (taste + time since last eaten), a cart to collect candidates and press "we'll eat it", and a party mode where the household picks together and the host decides.

## 3. Value
| Who | Value |
|---|---|
| Individual | suggestions matching taste; forgotten dishes return; recipe + video in one place |
| Household | fast group decision, no forcing; host decides |
| Guest | joins a party with a link + name, no account |
| Nour | portfolio backend (ranking, real-time, external API, approval workflow, Clean Architecture) + real home use |

## 4. Roles
| Role | Can |
|---|---|
| Guest | join a party by link + name; add to shared cart. No history, no access outside that party |
| User | browse/filter/search; like/dislike; cart + "we'll eat it"; history; settings; submit preparation methods; host or join parties |
| Admin (Nour) | import from TheMealDB; review/translate/publish/reject; add dishes; approve preparation methods |

## 5. Core workflows
1. **Solo:** open app → personal ranked list → filter → dish page → add to cart → "we'll eat it" → history updated, dish drops temporarily.
2. **Pick for me:** one button → a random dish: 50% from what the fridge has most of, 30% liked, 20% never tried (D-85).
3. **Party:** host opens → shares link → participants add to shared cart, live counts → host presses "we'll eat it" → logged for each registered participant → party closes.
4. **Catalog (admin):** import by area → `PendingReview` → add Arabic name/edit → publish/reject; add missing dishes directly.
5. **Preparation method:** user submits under a dish → pending → admin approves → visible to all with author name.

## 6. Functional requirements
**Catalog**
- FR-01 Dish: AR/EN name, description, instructions; cuisine; YouTube video URL; image URL; prep minutes; effort (Quick/Normal/Feast); ingredients (phase 3).
- FR-02 Cuisine = country with a Region; filter by region or country.
- FR-03 Import from TheMealDB by area; re-import never duplicates.
- FR-04 Users see only `Published` dishes; publishing requires Arabic name.
- FR-05 Admin can publish, reject, edit, add.
- FR-06 Search AR/EN ignoring ة/ه, أ/إ/آ/ا, ى/ي, diacritics, case.

**Taste & ranking**
- FR-07 Like / dislike buttons per dish (removable).
- FR-08 Cart: add/remove; "we'll eat it" logs to history with date, clears cart; 30 s undo.
- FR-09 Personal rank = preference (like, times eaten, interest) × recency factor.
- FR-10 Cooldown default 7 days, user-adjustable.
- FR-11 Unknown dish for the user = neutral score.
- FR-12 "Pick for me" = random: 50% from dishes the fridge has most of, 30% liked, 20% never tried (D-85).
- FR-13 History page: what was eaten, when.

**Content & filters**
- FR-14 Preparation methods under dishes, admin-approved, shown with author name.
- FR-15 Fridge filter: ingredients → dishes ranked by % of ingredients available.
- FR-16 Time/effort filter.
- FR-17 Shopping list: all ingredients, or only missing ones.

**Party**
- FR-18 Registered user creates party → link.
- FR-19 Guest joins with name only.
- FR-20 Shared cart, real-time counts per dish.
- FR-21 Only host presses "we'll eat it", any dish.
- FR-22 Decision logged to every registered participant; their picks add interest.
- FR-23 Party closes on decision or 3 h inactivity.

## 7. Non-functional
- NFR-01 AR + EN only; UI Arabic RTL first.
- NFR-02 Egypt only.
- NFR-03 Stateless API, clear boundaries; no scale infra now.
- NFR-04 Security: role-protected admin, guest scoped to its party, validation on all user input, YouTube-only videos, secrets in user-secrets (never committed).
- NFR-05 API: DTOs, correct status codes, ProblemDetails.
- NFR-06 Quality: ranking unit-tested; every endpoint integration-tested; nothing "done" before tests pass.
- NFR-07 API not tied to React.

## 8. Out of scope
Payments, an iPhone app (Android is Phase 6, D-102), other languages/countries, microservices, caching, notifications (until web proves itself), AI recommendations.

## 9. Success
- Nour's household uses it most days for a month.
- Forgotten dishes get eaten again (visible in history).
- A real party ends with a decision in < 5 min.
- A recruiter can open a link and try it; repo is clean with tests.

# Aklena — Work Log

> **Starting a session:**
> 1. Read `01` → `00-design.md` → `03-decisions.md` → `02-checklist.md` → latest entry here.
> 2. Find the current phase and next task in `02-checklist.md`.
> 3. Anything **Needs Decision** or **Blocked** → ask Nour; never assume.
> 4. End of session: add a new entry **at the top** using this template:
>
> ```
> ## YYYY-MM-DD — short title
> **Phase / Task:**
> **Done:**
> **Files changed:**
> **Tests:** (command run + pass/fail)
> **New decisions:** (D-xx or none)
> **Issues / Blocked:**
> **Next:**
> ```

---

## 2026-12-11 — Solution scaffold
**Phase / Task:** Phase 1 / Task 1.1
**Done:** `Aklena.sln` with 4 src + 2 test projects on `net10.0`, one-way references, `GET /health`, README. Template sample files removed (WeatherForecast, `Class1.cs`, `UnitTest1.cs`, `.http`).
**Files changed:** `.gitignore` (generic pattern for local notes), `Aklena.sln`, `README.md`, `src/**`, `tests/**`, `docs/*`
**Tests:** `Health_Returns200` failed first (404), then passed. `dotnet build`: 0 warnings, 0 errors. `dotnet test`: 1 passed, 0 failed. `Aklena.Domain.Tests` has no tests until Task 1.2, so it prints "No test is available" (expected). Live check: `http://localhost:5095/health` returned 200 `Healthy`.
**New decisions:** none (D-30 and D-32 reworded with Nour's approval)
**Issues / Blocked:** none. .NET SDK 10.0.401, LocalDB and Node 24 are available. `dotnet-ef` is not installed yet (needed in Task 1.3).
**Next:** review + first commit, then Task 1.2 — catalog domain.

## 2026-12-11 — Plan finalized
**Phase / Task:** pre-Phase 1
**Done:** Design approved. Project docs created (English). Plan review added D-22..D-26; Nour approved them and decided D-27..D-32 (name Aklena, .NET 10, TypeScript, task-by-task review, English docs, Nour runs commits/pushes, no co-author trailers).
**Files changed:** `docs/*` only. No code yet.
**Tests:** none.
**New decisions:** D-12..D-32
**Issues / Blocked:** build and tests not run yet.
**Next:** Task 1.1 — scaffold solution.

## 2026-12-07 — Brainstorm
**Done:** discovery, decisions D-01..D-11, design draft.
**Next:** Nour approves design.

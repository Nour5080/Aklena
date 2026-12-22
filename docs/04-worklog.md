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

## 2026-12-23 — The first APK signed with our own key
**Phase / Task:** Phase 6 / Task 6.13 — In Progress.
**Done:** `mobile/scripts/build-release.ps1` builds, signs and checks the APK. Nour ran it and typed the password; the key is outside the repo.
**Files changed:** `mobile/scripts/build-release.ps1` (new), `mobile/README.md`, docs. The APK is in `deploy.local/`, which git ignores.
**Tests:**
- The script with a throwaway key: a new key, the same key again, and a wrong password, which stops it before the build.
- The real run: 6.5 minutes, 48 MB, arm64 and armv7, version 0.1.0 (code 1). `apksigner`: valid, v2 and v3, `CN=Aklena`. Both addresses are in the bundle. The permissions are the expected ones, not one more.
- SHA-256 of the certificate, public, for `assetlinks.json`: `e50d229e36d52190207a59f2bcc98233ea6322b9b718acef4595cffa3bfdb7c0`

**New decisions:** none.
**Issues / Blocked:** this APK has not been opened yet: it is for ARM phones, and the emulator is x86. The key still needs a second copy.
**Next:** install it on Nour's phone; try the login and a party. Then the server decision (Task 5.4), the share sheet and the party links.

---

## 2026-12-23 — A release build works
**Phase / Task:** Phase 6 / prepares Task 6.13.
**Done:** `mobile/.env.production` holds the two public addresses, so a release build also works from Android Studio. The steps are in `mobile/README.md`.
**Files changed:** `mobile/.env.production` (new, no secret in it), `.gitignore` (lets only this file in), `mobile/README.md`.
**Tests:** `gradlew app:assembleRelease` for arm64 and x86_64: 8.5 minutes, 56 MB. On the emulator, against the online API as a visitor: home, dish list, account tab and an unknown party open, no crash in the log.
**New decisions:** none.
**Issues / Blocked:** this build was signed with the public debug key, so it is only a test and goes to nobody. Not tried in a release build yet: login, a live party, a real phone.
**Next:** Nour makes the keystore and a signed APK in Android Studio. The server decision (Task 5.4), the share button and the party links (Task 6.13) are still open.

---

## 2026-12-23 — The app reviewed and fixed before its release
**Phase / Task:** Phase 6 / Task 6.12b — Completed.
**Done:** the whole app was read before the first release build, and everything found was fixed:
- A request without a full answer stops after 45 seconds and the screen offers to try again. Before, it could wait for ever, and a party stopped updating.
- A late answer to a password change or to "log out of all devices" no longer touches the next person's login.
- A phone clock that is far ahead: the login says so, and a guest stays in the party.
- A logout goes on when the phone's storage fails.
- The fridge lies above the tabs, so Back returns to the cart; it used to take over the dishes tab.
- Two quick taps open one screen, and a late answer does not open a screen over another one.
- The tray no longer jumps to its first dish when the details arrive during a swipe.
- Coming back to the app loads the cart, home, history and fridge again.
- Typed search text stays when a filter changes. A failed pull down says so at the top and tries page 1 again.
- An unknown link shows an Arabic page. The app no longer asks to draw over other apps or for the phone's files. Four Expo packages updated.

**Files changed:** `mobile/src/api/client.ts`, new `auth/account.ts`, `auth/session.ts`, `party/guestTokens.ts`, new `useOpen.ts`, `useOnReturn.ts`, `useWheel.ts`, `dishes/pages.ts`, `dishes/useDishPages.ts`, `app/dishes/fridge.tsx` (moved), new `app/+not-found.tsx`, the screens that open others, `app.config.ts`, `package.json`.
**Tests:** `npm test` 206 passed (188 before), types and lint clean. The debug build works, and the merged manifest of a release has none of the three permissions. On the emulator, against `Aklena_Tests`:
- no answer at all, and half an answer: both end with the message and the button; trying again works;
- double tap (6 of 6 open one screen), the fridge from the cart and Back, the list from the fridge;
- the tray with the old and the new code: the old one jumps, the new one does not;
- a failed pull down, the kept search text, a late "اختارلي", the cart after coming back to the app, unknown links;
- a party as a guest: a pick shows live, also after the live connection was refused twice; a guest that the server refuses gets the form to join.

Only by unit tests: the wrong clock, the late password and logout answers, the failing storage.
**New decisions:** D-109.
**Issues / Blocked:** the first check of the double tap failed: a screen that was just opened is not in front yet when the second tap comes, so `useOpen` also waits half a second. `npm audit` still names 17 packages, all in build and test tools or in a part of `react-native-svg` that the app does not use. No release build was made yet.
**Next:** a real party at home, the memory on the host, Nour's decision to stay or move; then Task 6.13.

---

## 2026-12-23 — The website is online
**Phase / Task:** Phase 5 / Task 5.4 — In Progress.
**Done:** Nour made the Pages project `aklena` and uploaded the built website with Wrangler: `https://aklena.pages.dev`.
**Files changed:** docs only.
**Tests:** from outside, as a visitor:
- http goes to https. The policy of D-107, `nosniff` and the referrer rule are there; `no-cache` on pages, one year on the built files; the script is the same file as the local build.
- `/dishes` and `/party/{code}` open directly, and a party that does not exist says so. `/.well-known/assetlinks.json` (a test file, empty) comes as JSON.
- In the browser: home, the dish list and the login page show, with photos from Flickr, Wikimedia and TheMealDB, both fonts, and nothing blocked. On a first visit the photos of the home page needed more than 4 seconds.

**New decisions:** none.
**Issues / Blocked:** not checked yet: accounts, a live party from phones, the count per visitor, memory, the log, and the first visit after hours of quiet.
**Next:** Nour logs in and holds a real party at home.

---

## 2026-12-23 — The API is online
**Phase / Task:** Phase 5 / Task 5.3 — In Progress.
**Done:** Nour ran the two scripts on the host's database, typed the settings and uploaded the Release build. The API answers on `https://aklena.tryasp.net`. The first start failed with 500.30 because the settings were not there yet.
**Files changed:** docs only.
**Tests:** from outside, reading only:
- `/health` 200 over http and https; other http addresses get 307 to https, also with a forged `X-Forwarded-Proto`; no loop.
- 137 published dishes; "مكرونه" and "مكرونة" find the same ones.
- `/api/cart` and `/api/admin/dishes` without a login 401; `web.config` and `appsettings.json` 404.
- `https://aklena.pages.dev` may call it, another site gets no CORS header. The headers of D-107 are there.
- Answers took 0.2 to 0.6 seconds from Nour's computer.

**New decisions:** none.
**Issues / Blocked:** not checked yet: the admin login, a live party over WebSockets, the count per visitor (D-72), memory, and the log.
**Next:** the website on Cloudflare Pages (Task 5.4).

---

## 2026-12-22 — The host's website and database made, scripts ready
**Phase / Task:** Phase 5 / Tasks 5.2 and 5.3 — In Progress.
**Done:** Nour made `aklena.tryasp.net` and a SQL Server database on MonsterASP.NET, uploaded a small page and asked support for HTTPS. The scripts for the tables and the dishes are ready in `deploy.local/` (ignored by git).
**Files changed:** docs only.
**Tests:** on an empty `Aklena_Tests`: the table script runs twice without an error (22 tables, 11 migrations). The dishes script loads 350 dishes (137 published), 544 ingredients and 3794 dish ingredients, each row the same as in the dev database, with no accounts; a second run stops and changes nothing. The dev database was only read.
**New decisions:** D-108.
**Issues / Blocked:** HTTPS waits for the host's support. Nothing is in the host's database yet.
**Next:** Nour runs the two scripts on the host's database.

---

## 2026-12-22 — Security headers and allowed host names (D-107)
**Phase / Task:** Phase 5, added after Task 5.1 — Completed.
**Done:** the website carries a Content-Security-Policy that lets it load only its own files, our photo hosts and the YouTube player, and call only our API. Every API answer carries `nosniff`, a policy that allows nothing, and `no-store`. The API answers only to the names in `AllowedHosts`: this computer by default.
**Files changed:** `SecurityHeaders.cs` (new), `Program.cs`, `appsettings.json`, `SecurityHeadersTests.cs` (new), `BehindProxyTests.cs`, `client/public/_headers`, `client/vite.config.ts`, a comment in `PhotoUrl.cs`, `README.md`, docs.
**Tests:** tests first — 5 cases failed before the change. `dotnet test` 738 passed (171 Domain, 567 Api), 0 failed; `npm run build` and `npm run lint` pass. The built website, served with its `_headers` next to a live API on the test database: photos from Flickr, Wikimedia and TheMealDB, fonts, a YouTube video, the login form, a live party over a WebSocket and six pages all worked with nothing blocked. A foreign script's ways out were tried by hand: a request and an image to another site, an inline script and an inline event were all blocked.
**New decisions:** D-107.
**Issues / Blocked:** the policy does not stop a page from being sent to another address, so it lowers the harm of a bad script and does not remove it. Not checked on Cloudflare itself yet (Task 5.4).
**Next:** Task 5.2 (the two accounts).

---

## 2026-12-22 — Task 5.1: ready for the hosts
**Phase / Task:** Phase 5 / Task 5.1 — Completed.
**Done:** Nour chose the trial of MonsterASP.NET + Cloudflare Pages (D-106), and the phase has its plan. The body limit of 256 KB now holds on IIS too (it was 30 MB there), the API uses workstation garbage collection, and the website carries its cache headers.
**Files changed:** `src/Aklena.Api/Program.cs`, `src/Aklena.Api/Aklena.Api.csproj`, `client/public/_headers`, `tests/Aklena.Api.Tests/AbuseLimitsTests.cs`, docs, `README.md`.
**Tests:** `dotnet test -c Release`: 730 passed (171 domain + 559 API). `npm run build` and `npm run lint` clean.
Rehearsal on IIS Express, Release build, Production settings, test database: `/health` answers over http, everything else goes to https without a loop (https was stood in for by the proxy's header), a 300 KB body gets 413, and a change in a party reaches all 10 WebSocket connections. Memory after 200 list requests: 68 MB private, 169 MB working set. The test database is small, so this is measured again on the host.
**New decisions:** D-106.
**Issues / Blocked:** Task 5.2 needs Nour: the two accounts. The cache headers are not checked on Cloudflare yet.
**Next:** Task 5.2.

---

## 2026-12-22 — Phase 5 started: free hosts compared
**Phase / Task:** Phase 5 — In Progress, research only. Started by Nour.
**Done:** the free plans of MonsterASP.NET, Azure, Render, Neon, Somee and Cloudflare compared, mostly from their own pages (table in `02-checklist.md`, Phase 5; it marks what came from a search result or was not found).
**Files changed:** docs only.
**Tests:** none; no account was made and nothing was put online.
**New decisions:** none yet.
**Issues / Blocked:** **Needs Decision:** the host. The pages of MonsterASP.NET disagree about HTTPS on the free plan, so it needs a trial first.
**Next:** Nour chooses the host → plan of Phase 5 → trial.

---

## 2026-12-22 — Phase 4 demo passed
**Phase / Task:** Phase 4 / Task 4.7 — In Progress (only the party at home is left).
**Done:** Nour ran the party demo on the dev DB with three screens on this computer: two accounts and a guest in a private window. Nour reported every step as expected.
**Files changed:** docs only.
**Tests:** by hand, by Nour:
- The second account and the guest join with the link and show on the host's screen without a refresh.
- All three pick dishes and the counts change on every screen. The second account takes back its own pick and has no button for the host's.
- The host decides on a dish that is not the top one, and all three screens show it. The meal is in the history of both accounts, the guest has no history, and the host's cart is as it was.

Not part of the demo, covered by API tests: the guest token on `/api/cart`, and a party closing after 3 hours.
**New decisions:** none.
**Issues / Blocked:** "a real party at home ends with a decision in < 5 min" was not measured. Other devices cannot open `localhost`, so it waits for the addresses of Phase 5.
**Next:** Nour approves Phase 5 → choose a free host (D-63, D-64).

---

## 2026-12-22 — Phone checks of Tasks 6.9 to 6.12
**Phase / Task:** Phase 6 — Tasks 6.9 to 6.12 Completed.
**Done:** the checks on the phone (Galaxy S22 Ultra, debug build) against the test database, with the website as the other person.
**Files changed:** docs only.
**Tests:** on the phone:
- 6.9: a dish eaten, the app left for 10 seconds: 17 seconds left on the way back, and undo brings the three dishes back and takes the meal out of the history.
- 6.10: a party of a website user joined as a guest with a name, then as a logged-in user with one tap after logging in from the party's screen. The party was started through the API, not with the website's button.
- 6.12, as a guest: a filter, two dishes picked, one taken back, and the room right after it, the same as on the server.
- 6.11: a pick on the website shows on the phone and a pick taken back on the phone shows on the website; the host takes the guest out from the website, and the phone says so; the phone locked, the decision made on the website, and after the unlock the phone shows it without a touch.

**New decisions:** none.
**Issues / Blocked:** Tasks 6.13 and 6.14 wait for the addresses of Phase 5.

---

## 2026-12-22 — Three website fixes: decide question, fridge, live party
**Phase / Task:** outside the checklist: problems of the website found while writing the app (Tasks 6.8 to 6.11).
**Done:**
- The question before a decision keeps the dish it was opened for. It followed the first plate, so a vote that arrived meanwhile could swap the dish under a button that cannot be undone. If the dish leaves the party meanwhile, the server refuses and the page says so.
- An ingredient added while the fridge is loaded again after a failed save no longer vanishes from the screen. The list is loaded when no save is waiting, and a list that got old on its way is not used.
- An open party page keeps trying to connect (at once, then after 1, 2, 4… up to 30 seconds) for as long as it is open. SignalR gave up after about 40 seconds, and never repeated a first try that failed. When the server refuses the hub token (401, 403, 404) it stops and loads the party, which says why.

**Files changed:** `client/src/pages/PartyRoom.tsx`, `client/src/FridgeProvider.tsx`, `client/src/party.ts`, this log.
**Tests:** the website has no unit tests, so each problem was first repeated in the browser against the test database, then checked again after the fix. Decide: votes changing behind the question, the asked dish taken out, a normal decision. Fridge: an ingredient added while the list loads and while the failing save is on its way, and a failed save alone; the screen and the server agree. Live: the API away for more than 70 seconds, a first connection that fails three times, a refused token (one try, then it stops), someone taken out with the page open. `npm run build` and `npm run lint` pass.
**New decisions:** none.
**Issues / Blocked:** none.
**Next:** the phone checks of 6.9 to 6.12, when the phone is free.

---

## 2026-12-22 — Task 6.12: dishes inside a party
**Phase / Task:** Phase 6, Task 6.12 — In Progress: written and checked on the emulator, the check on the phone is left.
**Done:** the dish list and the dish page open inside a party (D-81) with every filter, a button that adds the dish or takes your pick back, how many want it, and a bar that leads back to the room. Links from there stay in the party. A guest sees no account buttons. When the host takes someone out or decides while they are looking at dishes, they come back to the party's screen, which says so. The room got its links to the dishes.
**Files changed:** `mobile/src/party/` (`partyPick` with its test, `link`), `mobile/src/app/party/[code]/dishes/` (`_layout`, `index`, `[id]`), `mobile/src/app/party/[code]/index.tsx`, `mobile/src/components/` (`DishPage` and `DishListScreen`, moved out of `mobile/src/app/` so that both places use them; `PartyPickButton`, `PartyRoom`, `DishList`, `PreparationMethods`, `Button`), `mobile/src/dishes/listLink.ts`, docs.
**Tests:** `npm test`: 188 pass; types and lint clean. On the emulator as a guest, against the test database: a filter, a pick from the list and one from a dish page, another person's pick showing in the list by itself, one taken back, and the room right after it; a cuisine link staying in the party; taken out while the list was open, and as a logged-in user (whose cart and taste buttons are there) while a dish was open, then joining again; the decision while a dish was open; one live connection at a time while going between the room and the dishes. Not checked: the phone, a full party cart, a screen reader.
**New decisions:** none. The bar is at the bottom, near the thumb; on the web it is at the top.
**Issues / Blocked:** none.
**Next:** the phone checks of 6.9 to 6.12. Tasks 6.13 and 6.14 wait for the addresses of Phase 5.

---

## 2026-12-22 — Task 6.11: the party room, live
**Phase / Task:** Phase 6, Task 6.11 — In Progress: written and checked on the emulator, the check on the phone is left.
**Done:** the room as on the web: the tray with plates by votes and names around it, who wants what, "وأنا كمان", taking a pick back, the people, and for the host the decision, taking someone out and ending the party, each after a question. The decision fills the screen. Changes show by themselves while the room is in front; coming back to the app loads the party and connects again.
**Files changed:** `mobile/src/party/` (`watchParty`, `onTray` with their tests, `usePartyHub`, `usePartyState`, `texts`), `mobile/src/components/` (`PartyRoom`, `PartyTray`, `Decided`, `Cloth`), `mobile/src/app/party/[code]/index.tsx`, `mobile/src/app/dishes/[id].tsx`, `mobile/src/app/(tabs)/account/_layout.tsx`, docs.
**Tests:** the live connection and the tray's layout written first and seen failing. `npm test`: 186 pass; types and lint clean. On the emulator against the test database, with the website as the other person: a party started on the website and joined in the app; picks from each side show on the other; the API stopped for about a minute and started again, and the next change shows without a touch; the screen locked during the decision, then opened; the host takes out a guest, a logged-in user, and from the app the website's user, and each is told; deciding while the votes change behind the question; ending a party; twelve people and seven dishes; font size 1.5. Not checked: the phone, a screen reader, "remove animations" in this room, one connection only after another screen was in front (Task 6.12 brings the first such screen).
**New decisions:** none.
**Issues / Blocked:** different from the web on purpose: the question before a decision keeps its dish when the votes change (on the web it follows the selected plate); a renewed login does not reload the room; a new connection is tried for as long as the room is open. Found in the website: after the API is away for longer than about 40 seconds, an open party page stops getting changes until it is loaded again. Not fixed, it is Nour's call. The links to the dishes come in Task 6.12.
**Next:** Task 6.12, and the phone checks of 6.9 to 6.11.

---

## 2026-12-22 — Task 6.10: start and join a party in the app
**Phase / Task:** Phase 6, Task 6.10 — In Progress: written and checked on the emulator, the check on the phone is left.
**Done:** the party tab starts a party, or opens one from a pasted link, a whole message with the link inside, or the code alone. Before the room, a person joins with one tap, or as a guest with a name, or logs in and comes back to the same party. The room is only a list of people so far (Task 6.11).
**Files changed:** `mobile/src/party/` (`link`, `guestTokens`, `texts` with their tests, `usePartyState`), `mobile/src/auth/session.ts`, `mobile/src/components/` (`JoinParty`, `NoParty`), `mobile/src/app/(tabs)/party.tsx`, `mobile/src/app/party/[code]/index.tsx`, docs.
**Tests:** link, guest tokens and join texts written first and seen failing. `npm test`: 167 pass; types and lint clean. On the emulator, against the test database: a link to another site refused, our link, a taken name, joining as a guest, still in the party after the app is closed and opened, a guest taken out by the host, login from the party screen and joining with the account, starting a party, a missing, a full and a closed party. Not checked: the phone, a party started on the website itself (the parties were started through the API), pasting a whole message on the screen (only in the tests).
**New decisions:** none.
**Issues / Blocked:** every way a login ends goes through `clearToken`, so the guest tokens are deleted there (D-98). While typing a link, the emulator's keyboard changed `http` to `https`; the box now uses the keyboard for addresses, which leaves it alone.
**Next:** Task 6.11, and the phone checks of 6.9 and 6.10.

---

## 2026-12-22 — Task 6.9: cart, shopping list and history in the app
**Phase / Task:** Phase 6, Task 6.9 — In Progress: written and checked on the emulator, the check on the phone is left.
**Done:** the cart with "شيله" and "هناكله", a bar with a 30 second undo that stays right after leaving the app, the shopping list with "وريني الناقص بس" and a button to the fridge, and "أكلت إيه" by pages, opened from "حسابي".
**Files changed:** `mobile/src/cart/undo.ts` with its test, `mobile/src/components/` (`UndoBar`, `ShoppingList`, `Pager` new; `Screen` got `footer`), `mobile/src/app/(tabs)/cart.tsx`, `mobile/src/app/(tabs)/account/` (`history` new, `index`), `mobile/src/api/useApi.ts` (`put`), `mobile/src/useOnReturn.ts`, docs.
**Tests:** `secondsLeft` written first and seen failing. `npm test`: 131 pass; types and lint clean. On the emulator, against the test database: remove, eat, 10 seconds out of the app (30, then 18) and undo, undo with the API stopped (the bar stays), the bar gone when the time is up, a dish added from another device, an ingredient added to the fridge from the list, 23 meals on two pages, font size 1.5. Not checked: the phone, a screen reader, the server's answer to a late undo.
**New decisions:** none.
**Issues / Blocked:** found on the emulator and fixed: after a login on another screen, the cart was made in the background, and its first visit showed what it had loaded then, for example an empty cart. `useOnReturn` now loads again on that first visit too, for the home screen as well. Different from the website: when an undo fails because there is no connection, the bar stays for another try; the website hides it.
**Next:** the check on the phone, and Task 6.10.

---

## 2026-12-22 — Task 6.8: the home tray in the app
**Phase / Task:** Phase 6, Task 6.8 — Completed.
**Done:** the tray with the top 5 dishes. It turns with the arrows, a tap on a plate and a swipe (the plates follow the finger). "اختارلي" asks the server and spins the tray to its answer; a visitor gets the login. Under the tray: the cart button and the dish page, or the login for a visitor. The dish list has "اختارلي من دول" for people with an account, with the filters that are on. With "remove animations" on, the tray jumps.
**Files changed:** `mobile/src/dishes/` (`wheel`, `pickDish` with their tests), `mobile/src/useWheel.ts`, `useStill.ts`, `useOnReturn.ts`, `mobile/src/api/useApi.ts` (`refresh`), `mobile/src/components/` (`Wheel`, `Garnish`, `AddToCart` new; `DishList`), `mobile/src/app/(tabs)/index.tsx`, docs.
**Tests:** the steps of the tray, the swipe and the pick written first and seen failing. `npm test`: 126 pass; types and lint clean. On the emulator, as a visitor: arrows, swipes both ways, a tap on a side plate, a long name, opening a dish and back to the same place, scrolling from the tray, font size 1.5. Against the test database: 1, 2 and 7 dishes, four picks in a row gave four dishes, animations removed, the cart button, a pick with the API stopped, the pick in the list with and without a match. On the phone (Galaxy S22 Ultra): arrows, swipes both ways, a tap on a side plate, opening a dish and back, login from "اختارلي", four picks in a row gave four dishes, the cart button, the pick in the list, logout. Not checked: "remove animations" on the phone itself, a screen reader.
**New decisions:** none.
**Issues / Blocked:** the screen stays alive behind the others, so it asks for the top 5 again each time the person comes back; when they changed, the tray starts again at its first dish. Found on the emulator and fixed: the cart button worked while the tray was still turning, and would have added a dish that was not shown yet. Reading the website's code, its cart button is hidden at that moment, so it does not have this.
**Next:** Task 6.9.

---

## 2026-12-22 — Task 6.7: the fridge in the app
**Phase / Task:** Phase 6, Task 6.7 — Completed.
**Done:** "عندي إيه في التلاجة؟" from the dish list: search, suggestions, add, remove, empty, 50 at most. With an account it is saved in the account (D-82); a visitor's is only in memory (D-83) and is not copied by a login. The list has "وريني اللي أقدر أعمله باللي عندي", with the match and what is missing on each card; the dish page marks "عندي" and "ناقصك". Opening the fridge again brings what was changed on the website.
**Files changed:** `mobile/src/fridge/` (new: `store`, `FridgeProvider`, `fridgeContext`), `mobile/src/dishes/listLink.ts`, `mobile/src/components/` (`FridgePicker` new; `Chip`, `DishList`), `mobile/src/app/` (`_layout`, `(tabs)/dishes/fridge` new, `(tabs)/dishes/index`, `dishes/[id]`), docs.
**Tests:** the rules of the fridge written first and seen failing. `npm test`: 112 pass; types and lint clean. On the emulator, as a visitor: suggestions, search, the filtered list, the marks on a dish. Against the test database: a visitor with 4 ingredients logs in and sees an empty fridge, two quick adds and a remove reach the server, a change from another device shows, a logout empties it, a second person sees nothing of the first, a save with the API stopped shows the error and "جرّب تاني" works, empty. On the phone, with the website open beside it: two ingredients added in the app show on the website, one removed on the website is gone in the app, a logout empties it. Not checked: the limit of 50 on the screen.
**New decisions:** none.
**Issues / Blocked:** the rules are in a file without React (`store.ts`), so that they can be tested. One difference from the website: after a failed save the real list is loaded only when no other save is waiting. On the website an ingredient added right after a failed one can disappear from the screen although it was saved; found by reading the code, not tried there, and not changed.
**Next:** Task 6.8.

---

## 2026-12-22 — Task 6.6: the dish page in the app
**Phase / Task:** Phase 6, Task 6.6 — Completed.
**Done:** the web's dish page: name, photo and its credit, facts, like and dislike, the cart button, ingredients, steps, video, preparation methods (read, send, delete your own) and other dishes. The cart tab shows how many dishes are in the cart, and nothing after a logout. English texts start from the left. The cuisine opens the list with that cuisine only.
**Files changed:** `mobile/src/cart/` (new), `mobile/src/openLink.ts`, `fit.ts`, `direction.ts` and `dishes/steps.ts` with their tests, `mobile/src/components/` (`BilingualText`, `Ingredients`, `MoreDishes`, `PhotoCredit`, `PreparationMethods`, `Steps`, `TasteButtons`, `TasteLine`, `TextLink`, `Video` new; `Button`, `Cloth`, `DishList`, `Screen`), `mobile/src/app/` (`_layout`, `(tabs)/_layout`, `(tabs)/dishes/index`, `dishes/[id]`), docs.
**Tests:** links, steps and the size of the name written first and seen failing; the direction of a text got its test with its code. `npm test`: 101 pass; types and lint clean. On the emulator, as a visitor: a full dish, the longest name, a dish with no photo, a dish that is not there, the cuisine, the photo's two links, the video, font size 1.5. Against the test database: login from the dish page and back to it, like, dislike, clearing it, cart in and out, a method that is too short, sent, and deleted, a dish with English steps only. On the phone: the longest name, a dish with no photo, a dish that is not there, English steps only, a login from the dish page and back to it. Not checked: the video and the photo's links on the phone, a screen reader, the message for a full cart, the "عندي" and "ناقصك" marks (the fridge comes with Task 6.7).
**New decisions:** none.
**Issues / Blocked:** the video opens in YouTube or the browser; the app has no player of its own. Links that are not `https` do nothing.
**Next:** Task 6.7.

---

## 2026-12-22 — Task 6.5: the dish list in the app
**Phase / Task:** Phase 6, Task 6.5 — Completed.
**Done:** all dishes, 9 at a time with the next ones near the end, search, and the web's five filters in a window from the bottom. Pull down loads the list again. A failed next page keeps the dishes with "جرّب تاني" under them. Two cards in a row, one when the phone's font is large. Back from a dish shows the same place. The list belongs to a person and a set of filters, so another account starts with an empty one.
**Files changed:** `mobile/src/dishes/` (new), `mobile/src/components/` (`Cloth`, `DishCard`, `DishList`, `FilterSheet` new; `Screen`), `mobile/src/app/(tabs)/dishes/`, `mobile/src/app/dishes/[id].tsx`, docs.
**Tests:** the query and the page logic written first and seen failing. `npm test`: 78 pass; types and lint clean. On the emulator, as a visitor: filters, search, no results, a page that fails with the API stopped and then loads, pull down, a dish and back, font size 1.5. On the phone: a filter, a scroll past the third page, a dish and back to the same place. Not checked: a logged-in person's order.
**New decisions:** none.
**Issues / Blocked:** the countries are closed behind one button in the filter window, because the app has no drop-down like the web's. The dish page shows only the photo and the name until Task 6.6. The fridge filter comes with Task 6.7, "اختارلي" with Task 6.8. Changing the phone's font size while the app is open starts it again on its first tab.
**Next:** Task 6.6.

---

## 2026-12-22 — Task 6.4: accounts and session in the app
**Phase / Task:** Phase 6, Task 6.4 — Completed.
**Done:** login, register, settings (days, password, "اخرج من كل الأجهزة", version number) and logout, with the web's texts and rules. The token is kept in the phone's encrypted storage. A user's login is renewed when the app is opened and the token is older than a day (D-103); an answer that arrives after a logout or a password change is dropped. A screen that needs an account asks for the login and comes back to itself. A release build does not start with an address that is not `https`.
**Files changed:** `mobile/src/api/`, `mobile/src/auth/`, `mobile/src/app/` (`login`, `register`, `account/`, `cart`, `_layout`), `mobile/src/components/` (`AccountPage`, `NeedsLogin`, `Panel` new; `EmptyState`, `Field`, `Plate`, `Screen`), `mobile/src/useAction.ts`, `mobile/src/version.ts`, `mobile/src/test/`, `mobile/__mocks__/`, `mobile/README.md`, docs. The tests of `src/shared/` now stand beside their files.
**Tests:** client, session, renewal and address tests written first and seen failing. `npm test`: 65 pass; types and lint clean. On the phone, against the test database: still logged in after the app was closed and opened; "log out of all devices" from another device made the app ask for a login on the next request. On the emulator: register, wrong password, change of password (the other device got 401), saving the days, no connection and "جرّب تاني", and a renewal with the clock 25 hours ahead. Not checked: a screen reader, a release build.
**New decisions:** none.
**Issues / Blocked:** found on the emulator and fixed: the keyboard covered the button of the form, so every screen now makes room for it; the cart tab showed a back arrow. After the commit, also reproduced and fixed: going back while a slow login was on its way threw the person out of the screen they were on, and two quick taps on "دخول" left a second login form behind. The login screen now closes itself, and only while it is in front. `useAction`, planned for Task 6.9, was needed here already.
**Next:** Task 6.5.

---

## 2026-12-22 — Task 6.3: the app's look, tabs and shared code
**Phase / Task:** Phase 6, Task 6.3 — Completed.
**Done:** five tabs from the right (الرئيسية، الأطباق، اللمّة، السلة، حسابي) with empty screens on the web's cloths; the base components (plate, buttons, text box, messages, empty state, confirm window, chips, icons); the types, labels, error texts and helpers copied from the web; the app icon, drawn from the website's. The check screen of Task 6.1 is gone.
**Files changed:** `mobile/` (`assets/`, `src/theme.ts`, `src/components/`, `src/shared/`, `src/app/`, `app.config.ts`, `package.json`, `tsconfig.json`, `README.md`), docs.
**Tests:** the first ones in `mobile/`: 28 pass (`npm test`); types and lint clean. The components were looked at on the phone, and on an emulator 360 dp wide with Android's largest font. The confirm window closes with the back button. Not checked: a screen reader.
**New decisions:** none.
**Issues / Blocked:** found on the devices and fixed: a dish without a photo stopped the app (a letter of size 0 on the first draw); with a large font the dots of a last ي were cut, so the text styles have no `lineHeight`; some phones report no space for their navigation line, so the tabs keep at least 10 dp. On Android 17 the debug build asks for "nearby devices": that comes from React Native's debug tools. Check in Task 6.14 that the release build does not ask.
**Next:** Task 6.4.

---

## 2026-12-22 — Task 6.2: a user can renew the login (D-103)
**Phase / Task:** Phase 6, Task 6.2 — Completed.
**Done:** `POST /api/auth/renew` gives a user with a valid token a new one for 7 days. The old token keeps working until its own end. Refused: a visitor, a party guest, an expired or cancelled token (401), an admin (403). The account is read again before the new token is made, so "log out of all devices" at the same moment still wins, and a user who became an admin does not get a 7-day admin token.
**Files changed:** `AuthController.cs`, `RenewTokenTests.cs` (new), `GuestIsolationTests.cs`, `README.md`, docs.
**Tests:** written first and seen failing. `dotnet test`: 171 domain and 558 API tests pass. With the stamp check and the role check taken out for a moment, the two tests about them failed, as they should.
**New decisions:** none.
**Issues / Blocked:** none. No client calls it yet: the app does in Task 6.4, the website does not (D-103).
**Next:** Task 6.3.

---

## 2026-12-22 — Wikimedia photos load from a host that answers (D-105)
**Phase / Task:** Phase 6, follow-up of Task 6.1 — Completed.
**Done:** a photo saved with a `thumb.wikimedia.org` link is asked for from `upload.wikimedia.org`, on the website and in the app. The saved links did not change.
**Files changed:** `client/src/photoSize.ts`, `client/src/components/DishImage.tsx`, `mobile/src/shared/photoSize.ts`, `mobile/src/app/index.tsx`, docs.
**Tests:** types and lint clean in both. In the browser, 116 photos of the dish list loaded, 59 of them from Wikimedia, and none failed; the full photo of one dish page too. On the phone all photo checks pass, small and full size. The unit tests of `cardPhoto` come with Task 6.3.
**New decisions:** D-105.
**Issues / Blocked:** a script that asked Wikimedia for 90 links in a short time got `429` for most of them, so not every full-size link was checked one by one. `npm run android` needs `ANDROID_HOME`: a terminal opened before it was set does not have it, and the build stops with "SDK location not found".
**Next:** Task 6.2.

---

## 2026-12-22 — Task 6.1: the app runs on a phone
**Phase / Task:** Phase 6, Task 6.1 — Completed. Phase 6 started before the Phase 4 demo and Phase 5, by Nour's decision (D-104).
**Done:** the Expo project in `mobile/`, written by hand with the versions of the official template, and a temporary check screen. All checks of `06-mobile-app.md` §8 passed on a phone, except photos from `thumb.wikimedia.org` (results there).
**Files changed:** `mobile/` (new), `.gitignore`, docs.
**Tests:** types and lint clean; the checks were done on a Galaxy S22 Ultra against the API on the test database. There are no unit tests in `mobile/` yet: they start with Task 6.3.
**New decisions:** D-104.
**Issues / Blocked:** the first build stopped after 18 minutes: a C++ file path of 265 characters, over the limit of the default CMake on Windows. `app.config.ts` now asks for CMake 3.31.6 on Windows; the next build took 3 minutes 18 seconds and reused part of the first. The debug APK is 76 MB. `react-dom` is pinned to 19.3.0, because npm otherwise takes a version that does not fit Expo's React. On Samsung phones `adb install` also installs into Dual Messenger: use `adb install --user 0`.
**Next:** Nour decides about the Wikimedia photos → Task 6.2.

---

## 2026-12-22 — Android app: design and plan
**Phase / Task:** Phase 6, planning only — Pending; it starts after the Phase 4 demo and Phase 5.
**Done:** the design (`06-mobile-app.md`) is approved: a native Android app with React Native and Expo in `mobile/`, built on this computer. Phase 6 has its 14 tasks in the checklist; the first one proves the doubtful parts on a phone, or stops. Phase 5 got one more line: what the host must give the app. The phase table in the checklist and the scope lines of the design and the BRD are up to date. Installed on the computer: Android Studio, Android SDK 37.0, JDK 17.
**Files changed:** docs only.
**Tests:** no code changed, so none were run. Java and `adb` answer with the right versions; no build was tried and no phone was connected yet.
**New decisions:** D-102, D-103 (approved by Nour).
**Issues / Blocked:** Microsoft does not list React Native for the SignalR client, so Task 6.1 tries it first.
**Next:** Nour does the Phase 4 demo → Phase 5.

---

## 2026-12-22 — Requests are counted before the login is checked (D-101)
**Phase / Task:** improvement, from the security review — Completed.
**Done:** a request over the limit gets its 429 without touching the database, and requests that end in 401 or 403 are counted too. People are still counted one by one, not by address: the limiter reads who it is from the token's signature.
**Files changed:** `Limits/RequestOwner.cs` (new), `RateLimitSetup`, `AuthSetup`, `Program.cs`, `AbuseLimitsTests`, docs.
**Tests:** tests first — 3 failed before the change (the refused request asked the database, and cancelled and forged tokens had no limit). The tests for guests, the hub and broken tokens passed from the start or were added after; breaking the code on purpose made the guest, hub and cancelled-token tests fail, as they should. `dotnet test` 720 passed (171 Domain, 549 Api), 0 failed.
**New decisions:** D-101.
**Issues / Blocked:** none.
**Next:** the rest of the review items are for Phase 5, or wait for a decision.

---

## 2026-12-22 — The local connection string moves to user-secrets
**Phase / Task:** improvement, from the security review — Completed.
**Done:** `appsettings.Development.json` is back to the LocalDB default, and the connection string of the development machine is in user-secrets, so a machine name cannot be committed by mistake. No code changed.
**Files changed:** `README.md` (the command), docs.
**Tests:** `dotnet ef dbcontext info` shows the server from user-secrets. The tests recreate their database, so the rows of the dev database were counted before and after a full run: no change. `dotnet test` 707 passed (171 Domain, 536 Api), 0 failed.
**New decisions:** none.
**Issues / Blocked:** none.
**Next:** the rest of the review items are for Phase 5, or wait for a decision.

---

## 2026-12-22 — Dish photos from known hosts only (D-100)
**Phase / Task:** improvement, from the security review — Completed.
**Done:** a dish photo must be an https link to TheMealDB, Wikimedia or Flickr. The admin form refuses any other link and names the three sites; the import adds the dish without its photo.
**Files changed:** `Domain/Common/PhotoUrl.cs` (new), `DishAdminService`, `ImportService`, `EditDish.tsx`, `PhotoUrlTests` (new), `AdminDishesTests`, `ImportTests`, `HomeDishesTests`, docs.
**Tests:** tests first — 7 cases failed while any https link was still accepted. One more test keeps the photos of our own recipes on these hosts; they already were. `dotnet test` 707 passed (171 Domain, 536 Api), 0 failed. `npm run build` and `npm run lint` pass. All 349 photos in the dev database are on these hosts (counted, nothing changed). The form was not opened in a browser: only a label changed.
**New decisions:** D-100.
**Issues / Blocked:** a photo from a new site needs its host added in `PhotoUrl`.
**Next:** a CSP header can be added on top in Phase 5.

---

## 2026-12-22 — The server closes a party connection itself (D-99)
**Phase / Task:** improvement, from the security review — Completed.
**Done:** someone the host removes, and an account that logs out of all devices or changes its password, loses its live party connections at once. Each gets a last `PartyChanged` first, so its page reloads and says what happened. A hub token made before the cancel can no longer watch a party.
**Files changed:** `Hubs/PartyConnections.cs` and `Auth/TokenStamp.cs` (new), `PartyHub`, `SignalRPartyNotifier`, `AuthSetup`, `AuthController`, `PartiesController`, `Program.cs`, `IPartyNotifier`, `PartyService`, `HubTokenService`, `PartyHubTests`, docs.
**Tests:** tests first — 5 new cases in `PartyHubTests` failed before the change (nothing was closed, and the old hub token still worked). `dotnet test` 689 passed (156 Domain, 533 Api), 0 failed. In the browser, over a real WebSocket and the test database: a removed guest got the message, the connection closed, the page said the host took them out, and nothing tried to reconnect; after a password change an open party page connected again by itself with the new token.
**New decisions:** D-99.
**Issues / Blocked:** there is still no limit on how many connections one person opens.
**Next:** the rest of the review items are for Phase 5, or wait for a decision.

---

## 2026-12-22 — Logging out deletes the guest tokens (D-98)
**Phase / Task:** improvement, from the security review — Completed.
**Done:** when a login ends, for any reason, the client also deletes the guest tokens of parties saved in this browser, so the next person on the device does not open a party in someone else's name.
**Files changed:** `client/src/party.ts`, `client/src/auth/AuthProvider.tsx`, docs.
**Tests:** `npm run build` steps and `npm run lint` pass; the script grew by 0.1 KB. The client has no unit tests, so it was checked in the browser against the test database: a guest joined a party, a wrong login left the guest token alone, a login and "خروج" deleted it with a second party's token and left an unrelated key, and the party's link then showed the join page. A token cancelled on the server gave the same result. The timer for a token that runs out and the "اخرج من كل الأجهزة" button call the same function and were not tried by themselves. No API code changed, so `dotnet test` was not run.
**New decisions:** D-98.
**Issues / Blocked:** a guest who never logs in keeps their token until it expires (4 hours).
**Next:** the rest of the review items are for Phase 5, or wait for a decision.

---

## 2026-12-22 — Undo keeps the cart's limit (D-97)
**Phase / Task:** improvement, from the security review — Completed.
**Done:** undoing "we'll eat it" puts back only as many dishes as fit in the cart's 30, the newest first. The meal is undone in any case, and what the user added since stays. The undo takes the same lock per user as adding to the cart (D-74), so the two cannot pass the limit together.
**Files changed:** `src/Aklena.Application/Taste/MealService.cs`, `tests/Aklena.Api.Tests/MealTests.cs`, docs.
**Tests:** tests first — `Undo_CartFilledAgain_StopsAtTheLimit_NewestFirst` (31 dishes) and `Undo_WhileAdding_StopsAtTheLimit` (40 dishes) failed before the change. `Undo_TwiceAtOnce_RestoresTheCartOnce` now sends real requests at once: its old way ran one undo inside the other's save, and with the lock the two would wait for each other. `dotnet test` 684 passed (156 Domain, 528 Api), 0 failed. With the lock taken out, `Undo_WhileAdding_StopsAtTheLimit` failed in 2 of 3 runs (32 and 33 dishes), so it catches a missing lock often, not always.
**New decisions:** D-97.
**Issues / Blocked:** in this rare case the page still says the cart is back as it was.
**Next:** the rest of the review items are for Phase 5, or wait for a decision.

---

## 2026-12-22 — HTTPS behind a proxy (D-96)
**Phase / Task:** improvement, from the security review — Completed in the code; the host's own setting waits for Phase 5.
**Done:** the API reads the visitor's address and "https" from the proxy's headers, and only from the proxy: this machine, or the networks in `Proxy:Networks`. Outside Development, http is redirected to https (port 443) and https answers carry HSTS for 30 days. `/health` is not redirected, because the host asks it over http from inside. If the host sets `ASPNETCORE_FORWARDEDHEADERS_ENABLED`, the headers are not read a second time.
**Files changed:** `src/Aklena.Api/BehindProxy.cs` (new), `src/Aklena.Api/Program.cs`, `src/Aklena.Api/appsettings.json`, `tests/Aklena.Api.Tests/BehindProxyTests.cs` (new), `tests/Aklena.Api.Tests/Infrastructure/TestAddress.cs`, docs.
**Tests:** tests first — of the 8 in `BehindProxyTests`, 4 failed before the change. The other 4 guard against mistakes in the change itself; three of these cases were checked by breaking the code (headers read twice, anyone trusted, `/health` redirected), and each was caught. `dotnet test` 682 passed (156 Domain, 526 Api), 0 failed. On a real server in Production mode with the test database: http gives 307 to https, https from the proxy gives 200 with HSTS, `/health` gives 200, and the 11th login in a minute gives 429 while another visitor is still answered.
**New decisions:** D-96.
**Issues / Blocked:** not tried behind a real proxy: there is no host yet.
**Next:** Phase 5 sets `Proxy:Networks` for the chosen host.

---

## 2026-12-22 — A rejected decided dish is hidden (D-95)
**Phase / Task:** improvement, from the security review — Completed.
**Done:** `PartyService.GetAsync` now reads the decided dish with `Status == Published`, the same filter the cart lines in that answer already use. A dish rejected after a party is decided no longer shows its name or photo in the party; the "اللمّة اتحسمت" screen already handles there being no dish. It stays in each participant's history (D-60), which keeps rejected dishes on purpose.
**Files changed:** `src/Aklena.Application/Parties/PartyService.cs`, `tests/Aklena.Api.Tests/PartyDecideTests.cs`, docs.
**Tests:** `Decide_DishRejectedAfterwards_IsHiddenFromTheDecidedParty` passes. Corrected later the same day: it was written together with the fix, not before it, and was first run with the fix in place. It was then run without the fix, and fails there as it should (the dish still shows). `dotnet test` 674 passed (156 Domain, 518 Api), 0 failed.
**New decisions:** D-95.
**Issues / Blocked:** none.
**Next:** the rest of the review items are for Phase 5.

---

## 2026-12-22 — One Watch per hub connection (D-94)
**Phase / Task:** improvement, from the security review — Completed.
**Done:** the party hub's `Watch` now runs once per connection. A second call on the same connection is refused before any database query, and a failed call counts too, so a watched or mistyped code cannot be sent again and again over one open socket. Watching again means a new connection, which is an HTTP request and is counted by the rate limiter (D-72). The web client already calls `Watch` once per connection, so it is unaffected.
**Files changed:** `src/Aklena.Api/Hubs/PartyHub.cs`, `tests/Aklena.Api.Tests/PartyHubTests.cs`, docs.
**Tests:** tests first — `Hub_SecondWatch_IsRefused_AndTheFirstStillWorks` and `Hub_WatchAfterAFailedOne_IsRefused` failed, then passed; `Hub_RemovedGuest_IsToldAndCannotWatchAgain` now reconnects before watching again. `dotnet test` 673 passed (156 Domain, 517 Api), 0 failed.
**New decisions:** D-94.
**Issues / Blocked:** none.
**Next:** the rest of the review items are for Phase 5.

---

## 2026-12-22 — The 9 new home dishes are published
**Phase / Task:** Task E.7, asked for by Nour — Completed.
**Done:** the 9 dishes of D-93 are published on the dev database. One SQL transaction that commits only if it matches exactly 9, with the same conditions as `Dish.Publish`: pending, with an Arabic name; it sets `PublishedAtUtc`. The 213 pending TheMealDb dishes were left alone. The running API was restarted so the new photo credits show.
**Files changed:** docs only.
**Tests:** no code changed, so `dotnet test` was not run. `GET /api/dishes` lists 137 dishes. As a visitor, each of the 9 opens with its Arabic name, time, ingredients and video; the 8 with a photo show its credit. The page of بيض باللانشون shows the letter on the plate, with no console errors.
**New decisions:** none.
**Issues / Blocked:** the 6 photos of a close dish (D-93) are now visible to users; بيض باللانشون has no photo.
**Next:** the 213 TheMealDb dishes still wait for review.

## 2026-12-22 — 9 more home dishes, waiting for review
**Phase / Task:** Task E.7, asked for by Nour — Completed.
**Done:** none of Nour's 9 names were there yet (only TheMealDb's French Onion Soup, which uses white wine and stays pending). They joined `MoreHomeDishes` with time, meals, country and a YouTube video each: ورقة لحمة, كوسة بالبشاميل, بيض باللانشون, شوربة خرشوف بالكريمة, سمان محشي, شوربة بصل (France, no wine), طاجن سبيط, طاجن كاليماري, صدور فراخ محشية مشروم. 8 have an open-license photo with its credit (5 from Wikimedia Commons, 3 from Flickr). `KnownIngredients` got سمان, سبيط, قلوب خرشوف. Added to the dev database as `PendingReview`.
**Files changed:** `MoreHomeDishes.cs`, `HomeDishPhotos.cs`, `KnownIngredients.cs`, docs. The D-93 row went in with commit `873eb0f`.
**Tests:** the list test failed first on the 3 unknown ingredients, then passed. `dotnet test` 671 passed (156 Domain, 515 Api), Release build. Dev database: 9 added, 112 already there, 3 ingredients created with their Arabic names; every ingredient has an Arabic name; a visitor gets 404 for a pending dish. All 8 photo links answer 200, and each license and photographer was read on the photo's own page.
**New decisions:** D-93.
**Issues / Blocked:** بيض باللانشون has no photo: the one found showed canned meat that looks like pork. 6 photos show a close dish: lamb kleftiko in paper, Greek moussaka with zucchini and potato, grape-stuffed quail, Spanish cuttlefish with onion (no tomato), Indian calamari in tomato gravy (blurry), goat cheese stuffed chicken. Only the artichoke soup and onion soup photos show the dish itself. The recipes are our own words; the videos were chosen by title and not watched.
**Next:** Nour reviews and publishes the 9.

## 2026-12-21 — Smaller photos in the lists (D-92)
**Phase / Task:** improvement, from Nour's question about caching — Completed.
**Done:** in the small places (the dish list, "more dishes", the cart, the history, the party list, the account tray, the party tray) the client now asks the photo host for a small copy: Flickr `_w` (400 px), Wikimedia `330px-`, TheMealDB `/medium` (350 px). A card shows 143 px of food; it used to get a 960–1024 px photo. Each rule was first checked live on every photo link: all 42 Flickr links, the TheMealDB sample and both Wikimedia originals work; Wikimedia answered with timeouts and `429` while being checked so often, so not every one of its 68 links was confirmed, and a small copy that fails falls back to the full photo, then the letter. All photos: `decoding="async"`. The dish page photo loads first (`fetchpriority="high"`, not lazy). The dish page, the home wheel, the decided party plate and the video keep the full photo. Phase 5 got the cache headers for our own built files.
**Files changed:** `client/src/photoSize.ts` (new), `client/src/components/DishImage.tsx`, the 8 places that use it, docs.
**Tests:** `npm run build` and `npm run lint` pass. Browser: the dish list shows 9 small copies (400, 330 and 350 px wide, all loaded, 26–46 KB each where the size can be read, against about 160 KB before); a missing photo tries the small copy, then the full one, then shows the letter; the dish page shows the 960 px photo, loaded first. The client has no unit tests, so `cardPhoto` was checked in the browser on one link of each kind.
**New decisions:** D-92.
**Issues / Blocked:** the cache headers wait for Phase 5 (the host). The dev server missed some of the edited files until they were touched again; it was not the code.
**Next:** Nour checks the lists in the demo.

---

## 2026-12-21 — A full README
**Phase / Task:** docs, asked for by Nour — Completed.
**Done:** `README.md` rewritten for someone who opens the repo for the first time: status per phase, features with their decision numbers, the ranking formula and the pick rule, an architecture diagram, run steps, tests, configuration, an API table and the repo layout. Two gaps of the old README are closed: a new database has no dishes, so the README now shows how to add the first ones (import a country, or call `POST /api/admin/imports/home-dishes`, whose button left the UI in D-86); and the API tests need LocalDB itself. Every route, number, path and link in it was checked against the code.
**Files changed:** `README.md`, docs.
**Tests:** no code changed, so `dotnet test` was not run.
**New decisions:** none.
**Issues / Blocked:** the phase table at the top of `02-checklist.md` is stale (it still says Phase 2 In Progress); the README follows the section headers. No screenshots yet: dish photos are not ours (D-69), so a screenshot in the repo needs Nour's call.
**Next:** Nour reads the README on GitHub after pushing.

## 2026-12-21 — The 11 new home dishes are published
**Phase / Task:** Tasks E.5 and E.6, asked for by Nour — Completed.
**Done:** the 10 dishes of D-90 and سمك فيليه مشوي (D-91) are published on the dev database. One SQL transaction that commits only if it matches exactly 11, with the same conditions as `Dish.Publish`: pending, with an Arabic name; it sets `PublishedAtUtc`. The 213 pending TheMealDb dishes were left alone.
**Files changed:** docs only.
**Tests:** no code changed, so `dotnet test` was not run. `GET /api/dishes` lists 128 dishes. As a visitor, each of the 11 opens with its Arabic name, time, ingredients, video and photo credit, and every photo loads in the browser.
**New decisions:** none.
**Issues / Blocked:** the photos of a close dish (D-90, D-91) are now visible to users.
**Next:** the 213 TheMealDb dishes still wait for review.

## 2026-12-21 — سمك فيليه مشوي, waiting for review
**Phase / Task:** Task E.6, asked for by Nour — Completed.
**Done:** a grilled version next to سمك فيليه مقلي: fillets in lemon, garlic and cumin, baked at 220°C on tomato, pepper and onion, then 3 minutes under the grill. 40 minutes, Quick, lunch and dinner, a YouTube video (cbc Sofra). Photo from Wikimedia Commons (Compassfoodie, CC BY-SA 4.0). Added to the dev database as `PendingReview`.
**Files changed:** `MoreHomeDishes.cs`, `HomeDishPhotos.cs`, docs.
**Tests:** `dotnet test` 671 passed (156 Domain, 515 Api), Release build. Dev database: 1 added, 111 already there, no new ingredient, every ingredient has an Arabic name. The photo link answers 200.
**New decisions:** D-91.
**Issues / Blocked:** the photo is a close dish: the page calls the fish pan-seared, with lemon slices, rice and vegetables on the plate. The video was chosen by its title and not watched.
**Next:** Nour reviews and publishes it with the other 10.

## 2026-12-21 — 10 more home dishes, waiting for review
**Phase / Task:** Task E.5, asked for by Nour — Completed.
**Done:** of Nour's 12 names, كباب حلة and سمك فيليه (as سمك فيليه مقلي) were already there. The other 10 joined `MoreHomeDishes` with time, meals, country and a YouTube video each: two potato trays, طاجن ورق عنب بالكوارع, ملوخية بالأرانب, ملوخية بالجمبري, مزاليكا, بط بالمرتة, بط بالبرتقال (France), بفتيك, طرب. Each has an open-license photo with its credit, 5 from Flickr and 5 from Wikimedia Commons. `KnownIngredients` got بط, أرانب, منديل ضاني, مستكة. Added to the dev database as `PendingReview`.
**Files changed:** `MoreHomeDishes.cs`, `HomeDishPhotos.cs`, `KnownIngredients.cs`, docs.
**Tests:** the list tests failed first on the 4 unknown ingredients, then passed. `dotnet test` 671 passed (156 Domain, 515 Api), Release build. On the dev database: 10 added, 101 already there, 4 ingredients created with their Arabic names; every ingredient line has an Arabic name. The visitor check was not done: the running API did not answer. All 10 photo links answer 200, and each license and photographer was read on the photo's own page.
**New decisions:** D-90.
**Issues / Blocked:** the recipes are our own words; the duck and rabbit times are typical ones, not measured. 7 photos show a close dish: meatballs in tomato sauce (no potatoes), a beef and tomato stew in a bowl, plain molokhia twice (no rabbit, no shrimp), a whole Peking duck, a roast duck leg with an orange slice, grilled kofta without caul fat (with the photographer's handwritten title on it). The videos were chosen by title and not watched.
**Next:** Nour reviews and publishes the 10.

## 2026-12-21 — The 71 new home dishes are published
**Phase / Task:** Task E.4, asked for by Nour — Completed.
**Done:** the 58 of the 71 that were still pending are published on the dev database (Nour had published the other 13). One SQL transaction that commits only if it matches exactly 58, with the same conditions as `Dish.Publish`: pending, with an Arabic name. The 213 pending TheMealDb dishes were left alone.
**Files changed:** docs only.
**Tests:** no code changed, so `dotnet test` was not run. `GET /api/dishes` lists 117 dishes (101 home, 16 TheMealDb); the details of every one open with a name, a photo and ingredients. In the browser, scrolling the dishes page to the end shows 117 dishes with every photo loaded and no console errors.
**New decisions:** none.
**Issues / Blocked:** the 12 photos of a close dish (D-89) are now visible to users.
**Next:** Nour repeats the demo; the 213 TheMealDb dishes still wait for review.

## 2026-12-21 — Photos for the 30 dishes that had none
**Phase / Task:** Task E.4, asked for by Nour — Completed.
**Done:** 30 open-license photos joined `HomeDishPhotos` with photographer, license and source page: 26 from Flickr, 4 from Wikimedia Commons. All 101 home dishes have a photo now. They were filled on the dev database through `HomeDishService`, which touches only an empty photo link.
**Files changed:** `HomeDishPhotos.cs`, `HomeDishesTests.cs`, docs.
**Tests:** the test for a dish without a photo was removed, because no such dish is left; a photo is still optional (D-88), but nothing tests that path now. `dotnet test` 671 passed (156 Domain, 515 Api). On the dev database: 30 filled, none added, names, steps and times unchanged. All 30 links answer, and each license and photographer was checked again on the page of the photo.
**New decisions:** D-89.
**Issues / Blocked:** 12 of the 30 show a close dish, not the same one; the list is in D-89. Four first picks were replaced after a second look (one had chorizo in it), with their links on the dev database. For the sausage dishes the page of the photo does not say which meat it is.
**Next:** Nour looks at the photos while reviewing the dishes, and publishes them.

## 2026-12-21 — 71 more home dishes, waiting for review
**Phase / Task:** asked for by Nour — Completed.
**Done:** Nour's list of 73 dishes was reviewed: two were repeats and were left out, 19 kept their recipes with fixes, and 52 were written from the start, without a source. The 71 joined `HomeDishes` (in `MoreHomeDishes.cs`) with their time, meals, country and video, and were added to the dev database as `PendingReview` through `HomeDishService`. 41 have an open-license photo with its credit. `KnownIngredients` got 21 names: 13 that were in the database in English only, and 8 new ingredients.
**Files changed:** `HomeDishes.cs`, `MoreHomeDishes.cs`, `HomeDishPhotos.cs`, `HomeDishService.cs`, `KnownIngredients.cs`, `HomeDishesTests.cs`, docs.
**Tests:** written first (country, video, a dish without a photo). `dotnet test` 672 passed (156 Domain, 516 Api). On the dev database: 71 pending dishes, 67 with a video, 41 with a photo, every ingredient and quantity in Arabic; visitors still see the 46 published dishes, and a pending one answers 404.
**New decisions:** D-88.
**Issues / Blocked:** 30 dishes have no photo and 4 have no video. 14 of the photos show a close dish, not the same one (e.g. beef fajitas for chicken). The videos were chosen by title and not watched, so their quantities can differ from the recipe. Some dishes are close to published ones (e.g. حواوشي سجق and حواوشي).
**Next:** Nour reviews and publishes the 71, and repeats the demo.

## 2026-12-21 — Arabic ingredients for the imported dishes
**Phase / Task:** asked for by Nour — Completed.
**Done:** 24 ingredient names joined `KnownIngredients` (D-66) with their Arabic name, and with what they count as (Onions as بصل, Beef Shin as لحمة, ...), so the fridge match finds them. The list was applied to the dev database. The 135 English quantities of the 16 imported dishes (14 published, plus فول مدمس and شكشوكة) got an Arabic one; the English quantity stays.
**Files changed:** `KnownIngredients.cs`, docs.
**Tests:** `dotnet test` 670 passed. Through the API: no published dish shows an English ingredient or quantity any more.
**New decisions:** none.
**Issues / Blocked:** the names travel with the code; the quantities live only in the dev database (Phase 5). The dishes still waiting for review keep their English quantities. Borsch still says 2.5 kg of potatoes.
**Next:** Nour reviews فول مدمس and شكشوكة, and repeats the demo.

## 2026-12-21 — Arabic recipes for the six dishes from other countries
**Phase / Task:** data only, asked for by Nour — Completed.
**Done:** The six published dishes that are not Egyptian got their time and Arabic steps in the dev database. Names: موز في الفرن (was Banana den Forno), بورش (was Borsch), كبسة, فطيرة فراولة. The English text stays. The kabsa text was short, so the oven heat and the times of the last two steps were added; the two recipes with alcohol name a replacement.
**Files changed:** docs only. Saved through `DishAdminService`, so the search text is up to date.
**Tests:** each dish compared before and after: only the name, the time and the Arabic steps changed. All 44 published dishes now have an Arabic name, a time and Arabic steps.
**New decisions:** none.
**Issues / Blocked:** like the Egyptian ones, this lives only in the dev database (matters for Phase 5). Some ingredient names and the quantities of the imported dishes are still in English. Borsch lists 2.5 kg of potatoes, which looks like a mistake in the source.
**Next:** Nour reviews فول مدمس and شكشوكة, and repeats the demo.

## 2026-12-21 — Filter by meal: breakfast, lunch, dinner
**Phase / Task:** change from Nour's demo — Completed.
**Done:** The dish list (also inside a party) filters by meal, and so does "pick for me" from the list. A dish can have several meals; the admin sets them in the dish form. The migration `DishMeals` adds the column and sets the meals of the 42 published dishes that are a meal, plus فول مدمس and شكشوكة.
**Files changed:** `MealTimes`, `Dish`, `DishFilter`, `CatalogQueries`, `DishAdminService`, `AdminDishDtos`, `HomeDishes`, `HomeDishService`, `DishesController`, migration `DishMeals`; client `Browse.tsx`, `EditDish.tsx`, `labels.ts`, `types.ts`; tests.
**Tests:** `dotnet test` 670 passed (156 Domain, 514 Api); client build and lint clean. In the browser on the test database: the admin set breakfast + dinner on a dish, and it came up under both and not under lunch. On the dev database after the migration: breakfast 5 dishes, lunch 37, dinner 18.
**New decisions:** D-87.
**Issues / Blocked:** none. The two published desserts have no meal and show only under "أي وجبة". Newly imported dishes start with no meal: set it while reviewing.
**Next:** Nour checks which meal each dish got, reviews فول مدمس and شكشوكة, and repeats the demo.

## 2026-12-21 — Two finished buttons leave the import page
**Phase / Task:** change from Nour's demo — Completed.
**Done:** Removed the home dishes card and the old-dishes ingredients card from the admin import page. The endpoints stay.
**Files changed:** `client/src/pages/admin/Import.tsx`, `client/src/api/types.ts`, docs.
**Tests:** `npm run build` + `npm run lint` clean; the page checked in the browser with a faked admin login.
**New decisions:** D-86 (asked for by Nour).
**Issues / Blocked:** none.
**Next:** Nour reviews and publishes فول مدمس and شكشوكة, and repeats the demo.

## 2026-12-21 — Arabic recipes for the imported Egyptian dishes
**Phase / Task:** data only, asked for by Nour — Completed.
**Done:** The 10 Egyptian dishes from TheMealDB got what they missed, in the dev database: the time (from start to table, without soaking or marinating, as in `HomeDishes`) and the steps in Arabic. Names fixed: ملوخية, طعمية, فتة, رز بشعرية; فول مدمس and شكشوكة got their first Arabic name and still wait for Nour's review. The steps are translated from the English text, which stays; koshari had no sauce there, so the tomato sauce and the garlic vinegar were added.
**Files changed:** docs only. Saved through `DishAdminService`, so the search text is up to date.
**Tests:** each dish compared before and after: only the name, the time and the Arabic steps changed. All 38 published Egyptian dishes now have a time and Arabic steps.
**New decisions:** none.
**Issues / Blocked:** this lives only in the dev database: importing into a new one brings the English back (matters for Phase 5). The ingredient quantities of these 10 dishes are still in English, and the koshari sauce is not in its ingredient list.
**Next:** Nour reviews and publishes فول مدمس and شكشوكة, and repeats the demo.

## 2026-12-21 — A better "pick for me"
**Phase / Task:** change from Nour's demo — Completed; the demo goes on.
**Done:** The pick was one of the top 5, so a new user got the first five dishes by name again and again. Now it draws a group first (50% fridge, 30% liked, 20% never tried), then a dish inside it, and it does not repeat the last 5 picks. The rule is in `PickCalculator` (Domain) and gets its random numbers from the caller, so the tests know the answer.
**Files changed:** new `src/Aklena.Domain/Taste/PickCalculator.cs`, `tests/Aklena.Domain.Tests/Taste/PickCalculatorTests.cs`, `client/src/pickDish.ts`; `RankingCalculator`, `CatalogQueries`, `DishesController`, `RankedCatalogTests`, `client/src/pages/{Home,Browse}.tsx`, docs (FR-12 too).
**Tests:** `dotnet test`: 660 passed (156 Domain, 504 Api). `npm run build` + `npm run lint` clean. Browser, test DB: five presses on the home page and one on the dish list, no repeats. Dev DB, read only: with the 5 most used ingredients 10 of 44 dishes reach the 50% match, with 8 of them 15.
**New decisions:** D-85 (the 50/30/20 is Nour's; replaces D-15).
**Issues / Blocked:** none.
**Next:** Nour repeats the demo: the party (Task 4.7), the fridge (Task I.4), the look (Task U.4).

## 2026-12-21 — The dish list loads while scrolling
**Phase / Task:** change from Nour's demo (Task U.4) — Completed; the demo goes on.
**Done:** The dish list shows 9 dishes and loads the next 9 by itself when the scroll gets within 300 px of the end. Back from a dish returns to the same place. Also fixed: a page opened from the middle of a long page started in its middle; now it starts at the top.
**Files changed:** new `client/src/useDishPages.ts`, `client/src/components/LoadMore.tsx`; `client/src/pages/Browse.tsx`, `client/src/components/Layout.tsx`, docs. The API did not change.
**Tests:** `npm run build` + `npm run lint` clean. Browser, dev DB: all 44 dishes with no repeats, Back, a filter, a failed page and its retry, 360 px and 1920 px, and a logout (the logged-in answers were faked in the browser). Not checked again inside a party, which uses the same list.
**New decisions:** D-84 (asked for by Nour).
**Issues / Blocked:** none.
**Next:** Nour repeats the demo: the party (Task 4.7), the fridge (Task I.4), the look (Task U.4).

## 2026-12-21 — A guest never sees another person's fridge
**Phase / Task:** fix from Nour's demo (Task I.4) — Completed; the demo goes on.
**Done:** A guest still saw what earlier people left: the visitor's fridge was one saved value in the browser, and it also held what accounts had added before D-82. Now it lasts for the open tab, a login empties it, and the old value is deleted. The dish list's address had the ingredients in it (`have=1,2,3`), so they stayed there after a logout, and Back brought them back; now it only says `fridge=1`.
**Files changed:** `client/src/{FridgeProvider.tsx,fridge.ts}`, `client/src/pages/{Browse,Fridge}.tsx`, docs. The API did not change.
**Tests:** `npm run build` + `npm run lint` clean. Browser: old saved value, refresh, new tab, and guest, logged-in person, next guest in one tab, with Back. The logged-in person's answers were faked in the browser, so no test account was added to the dev database.
**New decisions:** D-83 (asked for by Nour).
**Issues / Blocked:** two guests who use the same open tab, one after the other, still share it: nothing tells them apart.
**Next:** Nour repeats the demo: the party (Task 4.7), the fridge (Task I.4), the look (Task U.4).

## 2026-12-21 — A fridge for each person
**Phase / Task:** change from Nour's demo (Task I.4) — Completed; the demo goes on.
**Done:** The fridge was one value in the browser, so everyone who logged in on it shared it. Now it is saved with the account (`FridgeItems`, `/api/me/fridge`), and a visitor's stays in the browser. Logging in does not copy the visitor's fridge into the account, so an account starts empty.
**Files changed:** new `src/Aklena.Domain/Taste/FridgeItem.cs`, `src/Aklena.Application/Taste/FridgeService.cs`, `src/Aklena.Api/Controllers/FridgeController.cs`, `src/Aklena.Infrastructure/Persistence/Configurations/FridgeItemConfiguration.cs`, migration `FridgeItems`, `tests/Aklena.Api.Tests/FridgeTests.cs`, `client/src/{FridgeProvider.tsx,fridgeContext.ts}`; `AppDbContext`, `IAppDbContext`, `Program.cs`, `client/src/{fridge.ts,main.tsx,auth/*}`, `client/src/pages/{Fridge,Browse,DishDetails,Home}.tsx`, `client/src/components/{FridgePicker,ShoppingList}.tsx`, docs.
**Tests:** 16 new cases. `dotnet test`: 639 passed (138 Domain, 501 Api). `npm run build` + `npm run lint` clean. Browser, test DB: visitor, account A, account B and A again in one browser; quick clicks, reload, the dish filter, the API stopped.
**New decisions:** D-82 (asked for by Nour).
**Issues / Blocked:** none.
**Next:** Nour repeats the demo: the party (Task 4.7), the fridge (Task I.4), the look (Task U.4).

## 2026-12-21 — Browse inside the party, no lock
**Phase / Task:** Phase 4 / 4.7, changes from Nour's demo — Completed; the demo goes on.
**Done:** The host no longer locks joining: the link is the invitation. Everyone in the party, guests too, opens the dish list and the dish page inside the party (`/party/{code}/dishes`), with every filter, and adds dishes or takes their pick back from both. A bar on top leads back to the party. The old search dialog is gone.
**Know this:** someone the host removes still has the link and can come back with it (D-80).
**Files changed:** migration `DropPartyJoinLock`; `src/Aklena.Domain/Parties/Party.cs`, `src/Aklena.Application/Parties/{PartyService,Dtos/PartyDtos}.cs`, `src/Aklena.Api/Controllers/PartiesController.cs`; new `client/src/{usePartyState.ts,partyPick.ts,PartyPickProvider.tsx,pages/PartyDishes.tsx,components/PartyPickButton.tsx}`; `client/src/{App.tsx,party.ts,api/types.ts,pages/PartyRoom,pages/JoinParty,pages/Browse,pages/DishDetails,components/Layout,components/MoreDishes}.tsx`, `client/src/styles/{food,party-admin}.css`; party tests, docs.
**Tests:** the lock's 8 cases are deleted with it, 1 new case for coming back after being removed. `dotnet test`: 639 passed (138 Domain, 501 Api), with the fridge cases of the next entry. `npm run build` + `npm run lint` clean. Browser, test DB: a guest and a user add and take back from the list and the dish page, removed while browsing, party ended while browsing.
**New decisions:** D-80, D-81 (asked for by Nour).
**Issues / Blocked:** none.
**Next:** the fridge per person (D-82), then Nour repeats the demo.

## 2026-12-16 — Refused passwords
**Phase / Task:** Improvements: refused passwords — Completed.
**Done:** A refused login now takes about the same time with and without an account: `LoginGate` counts by email, with or without an account, and a password is hashed also when there is no account or it is locked. Every refused password, at login or when changing it, writes one warning in the log with the reason, the address and the account's id, never the password or the typed email.
**Measured:** on the test database, one refused login without an account went from 1 ms to 45 ms, next to 47 ms with one.
**Files changed:** `src/Aklena.Api/Controllers/AuthController.cs`, `src/Aklena.Api/Limits/LoginGate.cs`, `tests/Aklena.Api.Tests/RefusedPasswordTests.cs`, `tests/Aklena.Api.Tests/AbuseLimitsTests.cs`, `tests/Aklena.Api.Tests/Infrastructure/TestAddress.cs` and `TestLog.cs`, docs.
**Tests:** 11 new cases: 6 failed before the change, 5 keep what already worked. `dotnet test`: 630 passed (141 Domain, 489 Api).
**New decisions:** D-79 (Nour asked for both parts).
**Issues / Blocked:** none.
**Next:** Nour's demos: the party (Task 4.7), the fridge (Task I.4) and the look of the client (Task U.4).

## 2026-12-16 — The limits against abuse are approved
**Phase / Task:** Improvements: limits against abuse — Completed.
**Done:** Nour approved the numbers of D-72 as they are: in a minute, 10 for register and login and 30 for joining a party, per address, and 300 for everything, per person. D-72 and the comment in the code now also say that changing the password and logging out everywhere share the 10: both came later, in the same controller.
**Files changed:** `src/Aklena.Api/Limits/RateLimitOptions.cs` (a comment), docs.
**Tests:** no behavior changed. `dotnet test --filter FullyQualifiedName~AbuseLimits`: 14 passed.
**New decisions:** D-72 (approved by Nour).
**Issues / Blocked:** none.
**Next:** Nour's demos: the party (Task 4.7), the fridge (Task I.4) and the look of the client (Task U.4).

## 2026-12-16 — Faster ingredient list
**Phase / Task:** Improvements: faster ingredient list — Completed.
**Done:** `GET /api/ingredients` (the fridge picker) counted the published dishes again for every ingredient, twice. It now counts once for all of them with a `GROUP BY` and joins the result. The answer is the same.
**Measured:** on the dev data the list without a search went from 110 ms to 2 ms of SQL; with 3,000 made-up dishes the request went from 3.4 seconds to 14 ms. A search that finds only two or three ingredients is slightly slower (6 to 9 ms), because the count is now always for all of them.
**Files changed:** `src/Aklena.Application/Catalog/CatalogQueries.cs`, `tests/Aklena.Api.Tests/FilterTests.cs`, docs.
**Tests:** 1 new case, passing before and after the change (the behavior stays the same); it fails when the count ignores what counts as a main ingredient. The old and the new API gave the same answers to 33 requests, and the old and new SQL the same rows for 6 searches on the dev data. `dotnet test`: 619 passed (141 Domain, 478 Api).
**New decisions:** none.
**Issues / Blocked:** none.
**Next:** Nour reviews the numbers in D-72.

## 2026-12-16 — Change password
**Phase / Task:** Improvements: change password — Completed.
**Done:** the settings have a form for a new password. The API asks for the current one, changes the account's stamp with the password, so every other device is logged out at once (D-75), and answers with a new token, so this device stays in. A wrong current password counts as a wrong login (D-73). The web client no longer logs out when a request sent with the replaced token is refused a moment later.
**Files changed:** new `tests/Aklena.Api.Tests/ChangePasswordTests.cs`; `src/Aklena.Api/{Controllers/AuthController,Auth/AuthDtos}.cs`, `client/src/{api/client.ts,auth/AuthContext.ts,auth/AuthProvider.tsx,pages/Settings.tsx}`, docs.
**Tests:** 10 new cases, written first. `dotnet test`: 618 passed (141 Domain, 477 Api). `npm run build` + `npm run lint` clean. Browser, test DB, phone and laptop sizes: two different new passwords, a wrong current one, the same one again, then a real change: the page stayed open, a second token was refused, only the new password logged in. Also a request refused after the token was replaced (stays in) and a token that is really cancelled (logs out).
**New decisions:** D-78 (Approved).
**The test that hung (see the entry below) is explained:** the computer had no free memory. SQL Server gave memory back to Windows, then every sorted query waited 25 seconds for its share (`RESOURCE_SEMAPHORE`; its own memory history shows the same minutes), and four of them in `FilterTests.Pick_KeepsNewFilters` passed the 90 seconds. The query is fine: it asks for about 11 MB. When tests suddenly take minutes, close big programs first.
**Issues / Blocked:** a forgotten password cannot be reset: that needs an email service.
**Next:** Nour reviews the numbers in D-72.

## 2026-12-16 — The host keeps the party in order
**Phase / Task:** Improvements: the host keeps the party in order — Completed.
**Done:** the party page lists who is in, and the host can remove anyone (with their picks) and lock or unlock joining. Guests are marked "ضيف" on the tray, in the list and in sentences. A guest cannot use the name of the host or of anyone else inside, compared by the database like guest names. Invisible and control characters are refused in guest names and in new account names; normal emojis work. On a phone, a long name on the tray no longer leaves the screen.
**Deadlock found and fixed:** with people adding while the host removes them, about 1 request in 100 was a 500. EF sends one save as one batch, so a request that had already lost the race still locked cart rows while the winner needed them. Adding, removing a pick and removing a person now save the party's row first, alone, in a transaction, and stop there when they lost. Measured after: 0 errors in about 3,800 requests.
**Also:** the token check (D-75) is no longer cancelled when the browser leaves the page; each time it was logged as an error.
**Files changed:** new `src/Aklena.Domain/Common/PersonName.cs`, migration `PartyJoinLock`, `tests/Aklena.Api.Tests/PartyOrderTests.cs`, `tests/Aklena.Domain.Tests/Common/PersonNameTests.cs`; `src/Aklena.Domain/Parties/Party.cs`, `src/Aklena.Application/{Parties/PartyService,Parties/Dtos/PartyDtos,Abstractions/IAppDbContext,Abstractions/IUserDirectory}.cs`, `src/Aklena.Infrastructure/{Persistence/AppDbContext,Identity/UserDirectory}.cs`, `src/Aklena.Api/{Controllers/PartiesController,Controllers/AuthController,Auth/AuthSetup}.cs`, `tests/Aklena.Api.Tests/{PartyRaceTests,PartyHubTests,PartyJoinTests}.cs`, `tests/Aklena.Domain.Tests/Parties/PartyTests.cs`, `client/src/{pages/PartyRoom,pages/JoinParty,pages/Register,components/PartyTray}.tsx`, `client/src/api/{client,types}.ts`, `client/src/styles/party-admin.css`, docs.
**Tests:** 66 new cases, written first; the three about a lost race failed before the deadlock fix. `dotnet test`: 608 passed (141 Domain, 467 Api). `npm run build` + `npm run lint` clean. One old case changed: a guest name with an invisible right-to-left mark was a 409 (name taken) and is now a 400. Browser, test DB: remove, lock, unlock, the removed person's open page (guest and user), the messages for a taken name, a hidden character and a locked party.
**New decisions:** D-77 (Approved).
**Issues / Blocked:** one full run stopped because `FilterTests.Pick_KeepsNewFilters` hung for 90 seconds; nothing in the database log, and it did not come back in the next 10 full runs of the Api tests. Cause unknown; if it happens again, run with `--blame-hang-timeout 90s` to get a dump.
**Next:** Nour reviews the numbers in D-72.

## 2026-12-15 — Tokens that can be cancelled
**Phase / Task:** Improvements: tokens that can be cancelled — Completed.
**Done:** a user's token carries a hash of the account's security stamp, and every request compares it with the database. "اخرج من كل الأجهزة" in the settings changes the stamp, so every older token stops at once; a deleted account's token stops too. Admin tokens last 2 hours. The party hub no longer accepts user or guest tokens: the page asks for a hub token (1 minute, opens nothing else) for every connection, because this token is written in the URL.
**Files changed:** new `src/Aklena.Infrastructure/Identity/HubTokenService.cs`, `tests/Aklena.Api.Tests/TokenCancelTests.cs`; `src/Aklena.Infrastructure/Identity/JwtTokenService.cs`, `src/Aklena.Api/{Auth/AuthSetup,Controllers/AuthController,Controllers/PartiesController,Hubs/PartyHub}.cs`, `src/Aklena.Application/Parties/Dtos/PartyDtos.cs`, `tests/Aklena.Api.Tests/{PartyHubTests,ConflictRetryTests,Infrastructure/TestData,Infrastructure/ClientExtensions}.cs`, `client/src/{party.ts,pages/Settings.tsx}`, docs.
**Tests:** 14 new cases, written first. Two were also checked by breaking the code: a wrong password counted at the same instant must not bring the old stamp back, and the hub token must not get the default 5 extra minutes. The hub tests now connect with a hub token. Test users are now real rows with a stamp. `dotnet test`: 543 passed. `npm run build` + `npm run lint` clean. Browser, test DB: live update after the party was open for more than a minute, and after the server restarted; the token from the log was refused; after "log out of all devices" a second token was refused and its page showed a visitor.
**New decisions:** D-75 (Approved).
**Issues / Blocked:** a hub connection that is already open stays open after its user logs out everywhere; it only receives "something changed", without data.
**Next:** Nour reviews the numbers in D-72.

## 2026-12-15 — Photos for the last 7 home dishes, 20 dishes published
**Phase / Task:** Improvements: Egyptian home dishes, E.3 — Completed.
**Done:** all 30 home dishes have a photo now. For the last 7 there is no open-license photo of the Egyptian dish, so each shows the closest one that looks the same (list in D-76). On the dev DB, on Nour's request: the 20 home dishes that had a photo, ingredients and steps were published, and the 7 got their photo; Nour then approved them and they were published too, so all 30 are live there. This was done straight in the database (one transaction each, with the expected count checked), because nobody was logged in as admin there; they change the same columns as the admin page.
**Files changed:** `src/Aklena.Application/Catalog/HomeDishPhotos.cs`, `tests/Aklena.Api.Tests/HomeDishesTests.cs`, docs.
**Tests:** `Photos_EachDishHasOne_OpenLicensedAndCredited` red first (7 missing), then green. All tests: 529 passed (424 API, 105 domain). Licenses read from Flickr and Wikimedia, every link opened. The photos were looked at in a round crop, not in the app itself.
**New decisions:** D-76 (approved by Nour).
**Issues / Blocked:** the taro photo is the weakest match. Nobody cooked from the 30 recipes yet, so quantities and times are still unchecked.
**Next:** Phase 4 demo.

## 2026-12-15 — Limits that hold when requests come at once
**Phase / Task:** Improvements: limits that hold when requests come at once — Completed.
**Done:** the repeat after a failed save (D-65) runs only for a real conflict: EF's concurrency error or a duplicate in a unique index. One open party per host is now a rule of the database, so a second start at the same instant gets the first one's party. Adding to the cart and sending a method lock the user's row first, so one user's requests are counted one after another; other users do not wait.
**Files changed:** `src/Aklena.Application/{Abstractions/IAppDbContext,Common/ConflictRetry,Taste/CartService,Content/PreparationMethodService}.cs`, `src/Aklena.Infrastructure/Persistence/{AppDbContext,Configurations/PartyConfiguration}.cs`, new migration `OneOpenPartyPerHost`, new `tests/Aklena.Api.Tests/ConflictRetryTests.cs`, `tests/Aklena.Api.Tests/{CartTests,PartyRaceTests,PreparationMethodsTests,Persistence/PartyTablesTests}.cs`, docs.
**Tests:** 6 new; 5 failed first (the sixth, a new party after an inactive one, guards the new index). `Cart_AddSameDishAtOnce` now sends real parallel requests: a second add inside the first one's save would wait for it forever. `dotnet test`: 529 passed; the race tests four more times, all green. Measured again: 20 starts → 1 party, 60 adds → 30 dishes, 30 methods → 3; 2000 mixed requests from 5 users with no 500.
**Migration:** applied to dev after checking that no host had two open parties.
**New decisions:** D-74 (Approved).
**Issues / Blocked:** none.
**Next:** Nour reviews the numbers in D-72.

## 2026-12-15 — Wrong passwords stop the address, not the owner
**Phase / Task:** Improvements: limits against abuse — Completed.
**Done:** after 5 wrong passwords for an account, only the address that sent them waits 5 minutes; the owner logs in from their own. A right password forgets that address's wrong ones. The account itself locks for 5 minutes after 50 wrong ones from all addresses. The answer is the same 401 in every case; the login page now says "لازم تستنى 5 دقايق" instead of "the account stops".
**Files changed:** `src/Aklena.Api/Limits/{LoginGate,RateLimitSetup}.cs`, new `Limits/ClientAddress.cs`, `src/Aklena.Api/{Controllers/AuthController,Auth/AuthSetup}.cs`, `tests/Aklena.Api.Tests/{AbuseLimitsTests,AuthTests}.cs`, `client/src/pages/Login.tsx`, docs.
**Tests:** 4 new; 3 failed first; the fourth (a right password forgets the wrong ones) was checked by turning that line off and seeing it fail. `dotnet test`: 523 passed. `npm run build` + `npm run lint` clean. Browser, test DB: the wrong-password message, and the 429 message after 10 tries.
**New decisions:** D-73 (Approved).
**Issues / Blocked:** the count per address is in memory: a restart forgets it, the count per account stays in the database.
**Next:** Nour reviews the numbers in D-72.

## 2026-12-15 — Limits against abuse
**Phase / Task:** Improvements: limits against abuse — Completed.
**Done:** a request body is at most 256 KB. Requests are limited per minute: 10 for register + login per address, 30 for joining a party per address, 300 for everything per person (user, guest, or address for visitors); `/health` is free. Over the limit is a 429 with `Retry-After`, and the client says it in Arabic. Password checks for one account run one at a time, so the 5 tries of D-36 are counted also when they arrive together.
**Files changed:** new `src/Aklena.Api/Limits/{RateLimitOptions,RateLimitSetup,LoginGate}.cs`, `tests/Aklena.Api.Tests/AbuseLimitsTests.cs`; `src/Aklena.Api/{Program,Controllers/AuthController,Controllers/PartiesController,ErrorHandling/ProblemDetailsExceptionHandler}.cs`, `tests/Aklena.Api.Tests/Infrastructure/ApiFactory.cs`, `client/src/api/client.ts`, docs.
**Tests:** 10 new; 9 failed first (the tenth checks that a normal body still passes), then all green, three times in a row. `dotnet test`: 519 passed. `npm run build` + `npm run lint` clean. The 429 message was not checked in a browser.
**New decisions:** D-72 (needs Nour's review).
**Issues / Blocked:** the counts are in memory, right for one server. Behind a proxy they need forwarded headers (added to Phase 5).
**Next:** Nour reviews the numbers in D-72.

## 2026-12-15 — Photos of the home dishes
**Phase / Task:** Improvements: Egyptian home dishes, E.2 — Completed; E.3 (Nour's content) — In Progress.
**Done:** 23 of the 30 home dishes have a photo: links to open-license photos on Flickr and Wikimedia Commons, kept in `HomeDishPhotos` with photographer, license and source page. Each was looked at, and its license read from the source, not only from the search engine. "ضيف الأكل المصري" also fills the photo of a dish added before when it has none; it never replaces one. The dish page shows "الصورة: photographer، license (مقصوصة)" with both links, only while the dish has that photo.
**Files changed:** new `src/Aklena.Application/Catalog/HomeDishPhotos.cs`; `Catalog/{HomeDishService,CatalogQueries,Dtos/ImportDtos,Dtos/CatalogDtos}.cs`, `tests/Aklena.Api.Tests/HomeDishesTests.cs`, `client/src/pages/{DishDetails,admin/Import}.tsx`, `client/src/api/types.ts`, `client/src/styles/food.css`, docs.
**Tests:** 3 tests red first (photo on a new dish, filling a missing one, the credit), then green. `dotnet test`: 509 passed, twice in a row. `npm run build` + `npm run lint` clean. Browser, test DB with the 30 dishes already there: the button filled 23; list, dish page on laptop and phone size.
**New decisions:** D-71 (approved by Nour).
**Issues / Blocked:** no honest photo for 7 dishes (حمام محشي، قلقاس، رقاق، رز معمر، لحمة بالبصل، سمك سنجاري، بصارة): the plate shows the first letter. Several photos are the Turkish, Greek or Indian version that looks the same (listed by their source pages). The links depend on Flickr and Wikimedia; a broken one falls back to the letter. The first full test run had 199 failures with status 500; its log was not kept, so the cause is unknown (free memory was 1.8 GB), and it did not happen again in two runs.
**Next:** Nour presses the button again on the dev DB, reviews and publishes → Phase 4 demo.

---

## 2026-12-15 — 30 Egyptian home dishes
**Phase / Task:** Improvements: Egyptian home dishes, E.1 — Completed; E.2 (Nour's review) — Pending. U.4 still open.
**Done:** TheMealDB has only 8 Egyptian meals and all were imported, so 30 recipes are now in the code (`HomeDishes`): stuffed dishes, stews, oven, meat and chicken, fish, light. Each has Arabic name, description with servings, ingredients with quantities, steps, time and effort. "ضيف الأكل المصري" on the admin import page adds them as `PendingReview`, reuses the stored ingredients (by English name, any case), and applies the known ingredient list, which got 29 more names. A dish that was added before is never touched. Also fixed: on wide screens the search box on `/dishes` drifted away from the title when there were few results.
**Files changed:** new `src/Aklena.Application/Catalog/{HomeDishes,HomeDishService}.cs`, `tests/Aklena.Api.Tests/HomeDishesTests.cs`; `Catalog/{KnownIngredients,Dtos/ImportDtos}.cs`, `src/Aklena.Domain/Catalog/Dish.cs` (comment), `src/Aklena.Api/{Program,Controllers/AdminImportsController}.cs`, `client/src/pages/admin/Import.tsx`, `client/src/api/types.ts`, `client/src/styles/food.css`, docs.
**Tests:** `HomeDishesTests`: the 6 endpoint tests red first (404), then green. `dotnet test`: 506 passed. `npm run build` + `npm run lint` clean. Browser, test DB, as admin: 30 added, one published from its page and the rest through the API, search, fridge % and time filter find them, dish page on laptop and phone size.
**New decisions:** D-70 (approved by Nour).
**Issues / Blocked:** the recipes come from general knowledge and nobody cooked from them yet: check quantities and times before publishing. No photos: the plate shows the first letter. One full test run took 174 s instead of 22 because the PC was low on memory (LocalDB waited for it); the next run took 22 s.
**Next:** Nour presses the button on the dev DB, reviews and publishes → photos → Phase 4 demo.

---

## 2026-12-15 — Fridge suggestions refill
**Phase / Task:** Improvements: look of the client, U.4 — In Progress (first note from Nour's try)
**Done:** "ممكن يكون عندك" always shows 8 ingredients that are not in the fridge yet; adding one brings the next most used one. Before, the server sent only the 20 most used, so a fridge with those 20 left nothing to suggest. Now it sends up to 70 (50 the fridge can hold + 20), and the page shows 8 suggestions, or 20 results of a search. Clearing the search text brings the suggestions back, and a search whose results are all in the fridge says so.
**Files changed:** `src/Aklena.Application/Catalog/CatalogQueries.cs`, `client/src/components/FridgePicker.tsx`, `tests/Aklena.Api.Tests/FilterTests.cs`, docs.
**Tests:** `IngredientSearch_FullFridgeStillLeaves20` red first (20 instead of 70), then green; it replaces `IngredientSearch_AtMost20`. `dotnet test`: 498 passed. `npm run build` + `npm run lint` clean. Browser, dev DB: 8 suggestions at every step from an empty fridge to a full one (50).
**New decisions:** none.
**Issues / Blocked:** suggestions come only from ingredients used by published dishes (71 main ones now), as before.
**Next:** Nour keeps trying the new look → Phase 4 demo.

---

## 2026-12-15 — New look of the client
**Phase / Task:** Improvements: look of the client, U.1 to U.4 — In Progress (code done; waiting for Nour to try it). Phase 4 still waits for its demo.
**Done:** the approved prototype is now the real client. Home `/` is a tray that turns through the top 5 dishes, "اختارلي" spins it to the server's pick; the list moved to `/dishes` (old links with filters on `/` are redirected); the fridge has its own page; dish page with the photo on a plate, numbered steps (one per line of the text), ingredients around the plate, and YouTube's player loading only after a click; cart and party on a checked cloth; the party tray sizes plates by votes; party confirmations are in-page dialogs that focus the safe button; cart count in the header; admin tabs. Requests, undo timer and live party logic were kept as they were. One API addition: `imageUrl` on history rows.
**Files changed:** `client/src/styles.css` replaced by `client/src/styles/{base,food,party-admin}.css`; new `client/src/assets/*.webp`, `cart/`, `fit.ts`, `pages/{Home,Fridge}.tsx`, `pages/admin/AdminLayout.tsx`, 12 components; most existing pages and components; `src/Aklena.Application/Taste/{MealService.cs,Dtos/CartDtos.cs}`, `tests/Aklena.Api.Tests/MealTests.cs`, docs.
**Tests:** `History_HasDishImage` red first, then green. `dotnet test`: 498 passed (105 domain + 393 API), run on a copy of the code because the running API locks the dlls. `npm run build` + `npm run lint` clean. Browser, on a separate test DB (11 published dishes), as visitor, user, party host, party guest and admin: turn and pick, taste, cart → eat → undo → remove, fridge filter, party with 11 people and 8 dishes with live updates, decide, end; no sideways overflow on 16 pages at 320, 360, 768, 1024, 1280 and 1600 px; home with 1 and 2 dishes and without a photo.
**New decisions:** D-69 (approved by Nour).
**Issues / Blocked:** ingredient names around the plate and the ingredient pictures need Arabic ingredient names, so they show only after "املّي المعروف" is pressed on the dev DB. Reduced motion is handled in the code but was not tried with the system setting. The client has no automated tests.
**Next:** Nour restarts the API (history pictures) and tries the new look → button on the dev DB → Phase 4 demo.

---

## 2026-12-15 — Fridge improvements
**Phase / Task:** Improvements: fridge, I.1 to I.4 — In Progress (names approved by Nour; waiting for the button on the dev DB). Phase 4 still waits for its demo.
**Done:** found first that the main problem was data: on the dev DB none of the 187 ingredients had an Arabic name, a staple mark or a "counts as". Then: (I.1) an ingredient that counts as a staple is a staple in the fridge % and on the dish page; ids saved in the browser are read as their main ingredient in the list, pick and the shopping list; the four filters sit in one row on wide screens. (I.2) `KnownIngredients`: 187 names with Arabic name, 11 staples, 55 "counts as"; admin button that fills only ingredients nobody edited, creates a missing main, safe to repeat and to press twice at once. (I.3) cards show up to 3 missing ingredients and how many more; "عندك كل المكونات ✓" when nothing is missing. Order still by % (D-49).
**Files changed:** `src/Aklena.Application/Catalog/{FridgeIds,KnownIngredients,CatalogQueries,IngredientAdminService}.cs`, `Catalog/Dtos/{CatalogDtos,IngredientDtos}.cs`, `Taste/ShoppingListService.cs`, `src/Aklena.Api/Controllers/AdminIngredientsController.cs`, `client/src/pages/{Browse,DishDetails}.tsx`, `client/src/pages/admin/Ingredients.tsx`, `client/src/api/types.ts`, `client/src/styles.css`, tests `{FilterTests,ShoppingListTests,AdminIngredientsTests,KnownIngredientsTests}.cs`, docs.
**Tests:** written first and red for the missing behavior (5 for I.1, 7 for I.2, 5 for I.3); the others check rules that already held. `dotnet test`: 497 passed (105 domain + 392 API), 0 warnings. `npm run build` + `npm run lint` clean. Browser, test DB with a copy of the dev DB's dishes and ingredients: the button filled 187 of 187 and 0 the second time; "بصل" finds بصل أخضر (nothing before); Shawarma 66 %, Tamiya 50 %, Feteer 50 %. The check also showed that searching "ملح" offered butter (its name said "من غير ملح"): three names shortened.
**New decisions:** D-66, D-67, D-68 (approved by Nour).
**Issues / Blocked:** plain "بصل" is offered only after a dish that uses it is published (Koshari, Mulukhiyah are pending): 4 dishes published, 43 waiting. An old saved id is marked "عندي ✓" on the dish page only on that same ingredient.
**Next:** Nour restarts the API → presses the button on the dev DB → publishes more dishes. Phase 4 demo.

## 2026-12-15 — Reaction, settings, eat, undo: simultaneous requests
**Phase / Task:** Phase 4 / Task 4.7 — In Progress (waiting for Nour's demo)
**Done:** the second of two requests at once is no longer a 500; it gets the answer it would get if it came later. Reaction and settings: 204, the one saved last stays. "We'll eat it": 404, the cart is already cleared, one meal. Undo: 404, the meal is gone, the cart is restored once.
**Files changed:** `src/Aklena.Application/Taste/{ReactionService,SettingsService,MealService}.cs` (use `ConflictRetry`), `tests/Aklena.Api.Tests/{ReactionTests,SettingsTests,MealTests}.cs`, docs.
**Tests:** 4 new tests red first (500), then green. `dotnet test`: 473 passed (105 domain + 368 API), 0 warnings.
**New decisions:** none (same approach as D-65).
**Issues / Blocked:** still open: two "start party" calls at once (needs a unique index, so a migration) and the 7-day user token in the hub's query string (before Phase 5).
**Next:** Nour's demo → Phase 4 approval.

## 2026-12-15 — Personal cart: simultaneous adds
**Phase / Task:** Phase 4 / Task 4.7 — In Progress (waiting for Nour's demo)
**Done:** adding the same dish twice at once (a double click) gives 204 and one item instead of a 500, also when a party add stores the interest first. The repeat from D-65 moved out of `PartyService` to `ConflictRetry`, shared by both carts.
**Files changed:** `src/Aklena.Application/Common/ConflictRetry.cs` (new), `src/Aklena.Application/Taste/CartService.cs`, `src/Aklena.Application/Parties/PartyService.cs`, `src/Aklena.Application/Abstractions/IAppDbContext.cs` (comment), `tests/Aklena.Api.Tests/{CartTests,PartyRaceTests}.cs`, `tests/Aklena.Api.Tests/Infrastructure/RacingSave.cs`, docs.
**Tests:** 2 new tests red first (500), then green. `dotnet test`: 469 passed (105 domain + 364 API), 0 warnings.
**New decisions:** none (same approach as D-65).
**Issues / Blocked:** measured with a temporary test, not fixed: the second of two identical requests at once is a 500 for the first reaction to a dish, the first settings save, "we'll eat it" from the personal cart, and undo. "We'll eat it" logged one meal, not two. Still open from before: two "start party" calls at once (needs a migration) and the 7-day user token in the hub's query string (before Phase 5).
**Next:** Nour's demo → Phase 4 approval.

## 2026-12-15 — Party rules under simultaneous requests (D-65)
**Phase / Task:** Phase 4 / Task 4.7 — In Progress (waiting for Nour's demo)
**Done:** `Party.Status` and `LastActivityUtc` are a concurrency token, so a save whose party changed since it was read fails. `PartyService` then reads the party again and repeats the change (up to 15 times, with a short random wait), so the normal rules answer: 20 people and 30 dishes at most, one decision, nobody joins or adds after it, and someone who joins during the decision gets the meal. This replaces the three specific catches of the previous entry. A guest name is also checked by the database before saving, because it sees "منى" and "منـى" as the same name and C# does not.
**Files changed:** `src/Aklena.Application/Parties/PartyService.cs`, `src/Aklena.Application/Abstractions/IAppDbContext.cs` (exposes `ChangeTracker`), `src/Aklena.Infrastructure/Persistence/Configurations/PartyConfiguration.cs`, `tests/Aklena.Api.Tests/{PartyRaceTests,PartyJoinTests}.cs`, docs.
**Tests:** 12 new cases. 6 red against the old code; 3 (19 parallel joins, two look-alike names) red against the first version of this change; the other 3 (different dishes at once, two viewers of an inactive party, starting while the old one closes) passed before the change and failed with the token alone, so they guard the repeat. First version (5 attempts, no wait) failed with 6 or more real parallel joins; now 60 runs of 19 parallel joins gave no error (slowest 375 ms). `dotnet test`: 467 passed (105 domain + 362 API), 0 warnings.
**New decisions:** D-65 Approved by Nour. No migration: `dotnet ef migrations has-pending-model-changes` reports no changes.
**Issues / Blocked:** still open: two "start party" calls at once can open two parties for one host (not tested; no existing row to check, it needs a unique index, so a migration); the same dish added twice at once to the personal cart (`CartService.AddAsync`, not tested, probably a 500); the 7-day user token in the hub's query string (before Phase 5).
**Next:** Nour's demo → Phase 4 approval.

## 2026-12-15 — Party: simultaneous requests
**Phase / Task:** Phase 4 / Task 4.7 — In Progress (D-65, then Nour's demo)
**Done:** two requests at the same instant no longer give a 500; the second gets the answer it would get if it came later. Same guest name → 409; same user joining twice → the same participant; same person adding the same dish twice → 204 and one line; removing the same line twice → 404. Other database errors stay a 500, as in `ImportService`.
**Files changed:** `src/Aklena.Application/Parties/PartyService.cs`, `tests/Aklena.Api.Tests/{PartyRaceTests,IngredientImportTests}.cs`, `tests/Aklena.Api.Tests/Infrastructure/RacingSave.cs` (the "another request saves first" helper, moved out of `IngredientImportTests` to share it), docs.
**Tests:** 4 new tests red first (500), then green. `dotnet test`: 455 passed (105 domain + 350 API), 0 warnings.
**New decisions:** D-65 (Needs Decision).
**Issues / Blocked:**
- Correction to the 2026-12-12 entry: the 20th and 21st join at once do not give a 500, and the data does not stay correct. A temporary test gave 200 to both and 21 participants. The same kind of test showed two decisions at once logging two meals for one person, and a user joining while the host decides ending up in a closed party without the meal. Not fixed; D-65.
- Not tested, same pattern in the code: the 30-dish limit, two "start party" calls at once, and adding the same dish twice to the personal cart (`CartService.AddAsync`, probably a 500).
- Still open: the hub accepts a user token (7 days) from the query string. The request log is off in the current settings (`Microsoft.AspNetCore` = Warning), so decide before Phase 5.
**Next:** Nour decides D-65 → demo → Phase 4 approval.

## 2026-12-12 — Task 4.7: Phase 4 ready for the demo
**Phase / Task:** Phase 4 / Task 4.7 — In Progress (waiting for Nour's demo)
**Done:** Tasks 4.1–4.6 Completed. Final run: `dotnet build` 0 warnings, `dotnet test` all green, client build and lint clean. The `Parties` migration is applied to the dev DB.
**Files changed:** docs.
**Tests:** 451 passed (105 domain + 346 API), 0 warnings.
**New decisions:** none.
**Issues / Blocked:**
- The three-screen manual run (two accounts + a private window) is not done yet; it is the demo.
- The completion criterion "a real party at home ends with a decision in < 5 min" needs phones to reach the app. Today the link and the API are `localhost`, so another device cannot open them. Options for Nour: accept the same-PC run for now, set up the home network (API and Vite listening on the LAN address, `VITE_API_URL`, a CORS origin), or wait for Phase 5.
- Known limits found in review: the hub reads `access_token` from the query string for user tokens too (7 days, not only 4 h guest tokens), and the request log at Information level includes query strings. Two requests at the same instant (same guest name, the 20th and 21st join, or the same person adding the same dish twice) get a 500 instead of a 409/204; the database still keeps the data correct.
**Next:** Nour runs the demo on the dev DB → approves Phase 4 → Phase 5 (deployment, free only, D-63/D-64) waits for his approval.

## 2026-12-12 — Task 4.6: React party pages
**Phase / Task:** Phase 4 / Task 4.6 — Completed
**Done:** `/party/new` (logged in: "ابدأ لمّة"), `/party/:code` (anyone): no token or not a member → the join view (preview with the host's name; a user joins with one click, a visitor types a name and gets a guest token); members → the room: share link with "انسخ اللينك", participants (host and "(إنت)" marked), the shared cart with counts and names, "وأنا كمان" / "شيل اختياري", a dish search to add, host-only "هناكل ده" (with "متأكد؟", no undo) and "خلّص اللمّة", a banner for decided / ended. Live updates with `@microsoft/signalr` (`usePartyHub`: connect, `Watch`, reload on `PartyChanged`, watch again after a reconnect). `api()` takes an optional token; a guest token's 401 never logs a user out. Nav link "لمّة". Package `@microsoft/signalr` 11.0.0 (approved in D-62; the JS client works with the .NET 10 hub).
**Files changed:** `client/src/party.ts`, `client/src/pages/{NewParty,JoinParty,PartyRoom}.tsx`, `client/src/api/{client,types}.ts`, `client/src/App.tsx`, `client/src/components/Layout.tsx`, `client/src/styles.css`, `client/package.json`, `client/package-lock.json`, docs.
**Tests:** `npm run build` and `npm run lint` clean. Manual check on the test DB (API + client started locally): start a party as admin → room with link; a guest joined and added a dish with direct API calls → the admin's room updated live (no reload); "وأنا كمان" → count 2 with both names; added a dish from the search; decided the dish with count 1 (not the top one) → "هناكل: …" banner, write buttons gone, history shows source "Party", the guest can still read and gets 409 on a write. New party, logged out → join view with the host's name → joined as "كريم" → room as guest (no host buttons); the host added a dish from another session → the guest's room updated live. Not clicked: "خلّص اللمّة", the copy button, the 409/400 messages in the join form, two real browsers side by side (one browser + direct API calls stood in for the second person).
**New decisions:** none. Plan change: the guest token is kept after the party closes (the checklist said removed), so a guest still sees what was decided; it goes when it expires (4 h) or the server refuses it.
**Issues / Blocked:** none.
**Next:** Task 4.7 — phase close and demo to Nour.

## 2026-12-12 — Task 4.5: live updates (SignalR)
**Phase / Task:** Phase 4 / Task 4.5 — Completed
**Done:** Hub `/hubs/party` (`PartyHub`, policy `PartyMember`, so users and guests connect). `Watch(code)` checks membership with the same rules as the GET and adds the connection to the party's group; a non-member gets a `HubException` with our message (other errors stay hidden from the client). `IPartyNotifier` (Application) → `SignalRPartyNotifier` (Api) sends `PartyChanged` with no data after join, add, remove, decide, end, and when a party is closed for inactivity on use; adding a dish twice sends nothing. Both JWT schemes read `access_token` from the query string only on `/hubs/party` (browsers cannot send headers on WebSockets); on every other path it is ignored. Test package `Microsoft.AspNetCore.SignalR.Client` 10.0.16 added (approved in D-62).
**Files changed:** `src/Aklena.Api/Hubs/{PartyHub,SignalRPartyNotifier}.cs`, `src/Aklena.Application/Parties/{IPartyNotifier,PartyService}.cs`, `src/Aklena.Api/Auth/AuthSetup.cs`, `src/Aklena.Api/Program.cs`, `tests/Aklena.Api.Tests/{PartyHubTests.cs,Aklena.Api.Tests.csproj}`, docs.
**Tests:** 13 hub tests: 8 red first, then green. The "Watch fails" tests passed against the stub too (any error reaches the client as a generic HubException), so they now also check our message ("Party not found" / "Join the party first"). Tests use long polling, since the test server has no real sockets; the browser will use WebSockets with the token in the query string. All 451 passed (105 domain + 346 API), 0 warnings.
**New decisions:** none.
**Issues / Blocked:** none.
**Next:** Task 4.6 — React party pages.

## 2026-12-12 — Task 4.4: decide, end, inactivity
**Phase / Task:** Phase 4 / Task 4.4 — Completed
**Done:** `POST /api/parties/{code}/decide {dishId}` (host only, else 403; the dish must be a published dish in the party cart, else 400; any dish, not only the top one) → party `Decided` and closed, one `MealLog` (`Source = Party`, empty `ClearedCart`) per registered participant, guests nothing, personal carts untouched, all in one save. `POST /api/parties/{code}/end` (host only) → `Ended`, nothing logged. `MealService.UndoAsync` refuses a party meal (400), so nobody undoes the host's decision for everyone (D-60). The 3 h close on use (D-61) was already in place since Task 4.2; its tests are here: inactive for 3 h → `Ended` on the next request, writes 409, activity resets the 3 h, viewing does not, starting again gives a new party. Closed parties stay readable by members.
**Files changed:** `src/Aklena.Application/Parties/PartyService.cs`, `src/Aklena.Application/Parties/Dtos/PartyDtos.cs`, `src/Aklena.Application/Taste/MealService.cs`, `src/Aklena.Api/Controllers/PartiesController.cs`, `tests/Aklena.Api.Tests/PartyDecideTests.cs`, docs.
**Tests:** 18 new tests: 13 red first, then green; 5 passed from the start (missing dish → 400 from model validation; the four inactivity tests, because the lazy close came with Task 4.2). All 438 passed (105 domain + 333 API), 0 warnings.
**New decisions:** none (the undo refusal applies D-60 "no undo").
**Issues / Blocked:** none.
**Next:** Task 4.5 — live updates with SignalR.

## 2026-12-12 — Task 4.3: party cart
**Phase / Task:** Phase 4 / Task 4.3 — Completed
**Done:** `PUT /api/parties/{code}/cart/{dishId}` and `DELETE` for any member (user or guest token). Each person has their own line; adding twice does nothing; published dishes only; at most 30 different dishes (joining someone else's pick always works). Delete removes only the caller's own line, else 404. Each change is activity; `Party.Touch` now refuses a closed party, so writes on a closed party are 409. A registered participant's add counts interest like the personal cart (D-43); a guest's adds nothing. The interest code moved out of `CartService` into `InterestCounter`, shared by both carts (the personal-cart tests still pass). The cart methods live in `PartyService` next to the member checks, instead of a separate `PartyCartService` (plan file list updated).
**Files changed:** `src/Aklena.Application/Parties/PartyService.cs`, `src/Aklena.Application/Taste/{InterestCounter,CartService}.cs`, `src/Aklena.Domain/Parties/{Party,PartyCartItem}.cs`, `src/Aklena.Api/Controllers/PartiesController.cs`, `tests/Aklena.Api.Tests/PartyCartTests.cs`, `tests/Aklena.Domain.Tests/Parties/PartyTests.cs`, docs.
**Tests:** 13 API tests red first (1 passed already: no token → 401 comes from the policy), then green; the new domain test red, then green. All 420 passed (105 domain + 315 API), 0 warnings.
**New decisions:** none.
**Issues / Blocked:** none.
**Next:** Task 4.4 — decide, end, inactivity.

## 2026-12-12 — Task 4.2: create, join and guest token
**Phase / Task:** Phase 4 / Task 4.2 — Completed
**Done:** Second JWT scheme `PartyGuest` (audience `aklena-party`, claims `pid` + `party`, no `sub`, 4 h) and `GuestTokenService`. Policy `PartyMember` accepts the normal scheme or the guest scheme; every existing `[Authorize]` keeps the default scheme only, so a guest token is a 401 there (19 routes tested) and a visitor on the public dish list. `PartyService`: start (or get back the open party; one left 3 h closes on the way, D-61), preview (host display name, status, count), join (user with the account, same participant again; visitor with a guest name → guest token), read (participants with names only, cart lines with counts and who added them, decided dish). A guest token of another party → 404; a user who has not joined → 403 (new `ForbiddenException` → 403). Codes are compared case-sensitively after the lookup (the database compares text without case). The code route is `{code:length(22)}`, so other lengths are a 404 with no query.
**Files changed:** `src/Aklena.Application/Parties/{PartyService,PartyCaller}.cs`, `src/Aklena.Application/Parties/Dtos/PartyDtos.cs`, `src/Aklena.Application/Common/ForbiddenException.cs`, `src/Aklena.Infrastructure/Identity/GuestTokenService.cs`, `src/Aklena.Api/Auth/{AuthSetup,CurrentParticipant}.cs`, `src/Aklena.Api/Controllers/PartiesController.cs`, `src/Aklena.Api/ErrorHandling/ProblemDetailsExceptionHandler.cs`, `src/Aklena.Api/Program.cs`, `tests/Aklena.Api.Tests/{PartyJoinTests,GuestIsolationTests}.cs`, docs.
**Tests:** 40 new tests red first (stub service), then green (one fix on the way: a validation attribute on a record must sit on the constructor parameter, not on `property:`). All 406 passed (104 domain + 302 API), 0 warnings.
**New decisions:** none.
**Issues / Blocked:** known limit: two people joining at the same instant with the same name, or as the 20th and 21st, are stopped by the unique index / not by the count, and the loser gets a 500 instead of a 409. Fine for a household; can be caught later if it shows up.
**Next:** Task 4.3 — party cart.

## 2026-12-12 — Task 4.1: party entities and tables
**Phase / Task:** Phase 4 / Task 4.1 — Completed
**Done:** `Party` (start with the host as participant, join as user or guest, max 20, guest name 1–30 trimmed and unique ignoring case, inactive after 3 h, close if inactive, decide, end; a closed party refuses changes), `PartyParticipant`, `PartyCartItem`, `PartyCode` (16 random bytes → 22 base64url characters). New `StateConflictException` in the domain for "the state does not allow this" (full party, name taken, closed party) → 409, next to `DomainException` (bad input → 400). Configurations: unique code, unique (party, user) and (party, guest name), check "exactly one of user or guest name". Migration `Parties` (additive: three new tables) applied to the dev DB.
**Files changed:** `src/Aklena.Domain/Common/StateConflictException.cs`, `src/Aklena.Domain/Parties/{Party,PartyParticipant,PartyCartItem,PartyStatus,PartyCode}.cs`, `src/Aklena.Infrastructure/Persistence/Configurations/PartyConfiguration.cs`, `src/Aklena.Infrastructure/Persistence/Migrations/20261212112807_Parties*.cs` + snapshot, `IAppDbContext.cs`, `AppDbContext.cs`, `src/Aklena.Api/ErrorHandling/ProblemDetailsExceptionHandler.cs`, `tests/Aklena.Domain.Tests/Parties/PartyTests.cs`, `tests/Aklena.Api.Tests/Persistence/PartyTablesTests.cs`, docs.
**Tests:** 25 new tests red first (stubs), then green. All 366 passed (104 domain + 262 API), 0 warnings.
**New decisions:** none. Plan changes: the folder is `Parties` (a folder/namespace named `Party` clashes with the class); `DeletingParticipantUser_RemovesTheirLines` replaced, because SQL Server refuses two cascade paths (user → party → participant and user → participant), so the participant → user link is no-action; deleting the host still removes the whole party. There is no account deletion in the app today.
**Issues / Blocked:** none.
**Next:** Task 4.2 — create, join, guest token.

## 2026-12-12 — Phase 3 approved, Phase 4 started
**Phase / Task:** Phase 3 — Completed; Phase 4 — In Progress
**Done:** Nour ran the Phase 3 demo on the dev DB (after setting user-secrets and the fix for cancelled requests) and approved the phase; he started Phase 4.
**Files changed:** `docs/02-checklist.md`, `docs/04-worklog.md`.
**Tests:** —
**New decisions:** none.
**Issues / Blocked:** none.
**Next:** Task 4.1 — party entities and tables.

## 2026-12-12 — Fix: cancelled requests are not errors
**Phase / Task:** between Phase 3 and Phase 4 — Completed (asked by Nour during the Phase 3 demo)
**Done:** When the browser cancels a request (page left, React dev mode running an effect twice), ASP.NET Core cancels the request token and EF throws `TaskCanceledException`. It used to end as an unhandled error (500 + error log). `ProblemDetailsExceptionHandler` now treats an `OperationCanceledException` **while the client has gone** (`RequestAborted`) as normal: debug log, status 499 (client closed request), nothing written. A cancel while the client is still waiting (e.g. a timeout inside the server) stays a 500. The Visual Studio debugger can still stop on it (it stops on any exception thrown in our code); unticking "break when user-unhandled" for `TaskCanceledException` or running with Ctrl+F5 avoids that.
**Files changed:** `src/Aklena.Api/ErrorHandling/ProblemDetailsExceptionHandler.cs`, `tests/Aklena.Api.Tests/RequestCancelledTests.cs`, docs.
**Tests:** `ClientCancelled_IsHandledWithoutAnError` red first, then green; `CancelledButClientStillWaiting_StaysA500` guards the old behavior. All 341 passed (85 domain + 256 API), 0 warnings.
**New decisions:** none.
**Issues / Blocked:** none.
**Next:** Nour finishes the Phase 3 demo.

## 2026-12-12 — Phase 4 plan
**Phase / Task:** Phase 4 / planning — Completed (D-56..D-63 and the packages approved by Nour, 2026-12-12)
**Done:** Phase 4 (Party) planned: 7 tasks in `02-checklist.md` (entities, create / join / guest token, party cart, decide and close, SignalR, React, phase close), with review focus and named tests. New decisions D-56..D-62 (party cart as D-21's shared cart, link and limits, guest token on its own scheme, cart rules, decision, closing, live updates + two packages) and D-63 (deployment as its own Phase 5, host to choose) — all Proposed / Needs Decision. D-55 records Nour's way-of-working change (commits during the task, dev migrations applied, Nour pushes); working rules 2 and 3 updated to match.
**Files changed:** `docs/02-checklist.md`, `docs/03-decisions.md`, `docs/04-worklog.md`.
**Tests:** none (plan only).
**New decisions:** D-55 (Approved, Nour's instruction), D-56..D-63 (Needs Decision).
**Issues / Blocked:** Phase 4 starts only after the Phase 3 demo is approved and D-56..D-62 + the two packages are approved. Found while planning: every `[Authorize]` endpoint accepts any valid token and reads `sub`, so the guest token must not be a normal user token (D-58).
**Next:** Nour reviews D-56..D-63.

## 2026-12-12 — Task 3.9 Phase 3 close
**Phase / Task:** Phase 3 / Task 3.9 — In Progress (waiting for Nour's demo and Phase 4 approval)
**Done:** Final checks for Phase 3. Commits this phase: `a20bbdc` ingredients model, `54f1e7b` import, `44652ff` admin ingredients API, `2e9f511` filters, `12120e5` shopping list, `7b5400c` preparation methods, `aeaa477` admin pages, `10b1f4f` user pages.
**Files changed:** docs only.
**Tests:** `dotnet build` 0 warnings; `dotnet test` 339 passed (85 domain + 254 API); `npm run build` + `npm run lint` clean.
**New decisions:** none.
**Issues / Blocked:** none. Migrations `Ingredients` (applied by Nour) and `PreparationMethods` (applied per Nour's instruction) are on the dev DB. Known limits logged in the task entries: fill fails fast on a TheMealDB blip; a meal with no ingredients is reported on every fill; two submits at the same moment can pass the 3-pending check; a shared `have` link becomes your fridge once you edit it.
**Next:** Nour runs the manual demo (steps in `02-checklist.md`, Task 3.9) → Phase 4 approval.

## 2026-12-12 — Task 3.8 React user pages
**Phase / Task:** Phase 3 / Task 3.8 — Completed
**Done:** `fridge.ts` (ids in localStorage, `have` read / write, max 50, bad values dropped). Browse: "الوقت" and "المجهود" selects, fridge panel (search `/api/ingredients`, chips, clear), a toggle "وريني اللي أقدر أعمله باللي عندي" that puts `have` in the address, "عندك N٪" badge on cards, pick sends every filter except search and page. The filter is not applied by itself on page load: with it on, dishes without ingredient data disappear, so the user turns it on. Cart: shopping list under the cart (reloads when the cart changes), "missing only" on by default when the fridge has items. Dish page: ingredients with "عندي ✓" (by `mainId`) and "أساسي"; "طرق تحضير تانية" with author name, own unpublished ones labeled, delete own, submit form for logged-in users, plain text with `dir="auto"`.
**Files changed:** `client/src/fridge.ts`, `client/src/components/{FridgePicker,ShoppingList,PreparationMethods}.tsx`, `client/src/pages/{Browse,Cart,DishDetails}.tsx`, `client/src/styles.css`, docs.
**Tests:** `fridge.ts` written first as the shared contract; pages written from a written spec and reviewed. Fixed after review: list keys on dish ingredients and shopping uses (the same ingredient can appear twice in a dish, and one dish can use the same main ingredient twice → duplicate React keys). `npm run build` + `npm run lint` clean. Manual check against the test DB: added an ingredient to the fridge (saved in localStorage) → toggle → `?have=` in the address, one card with "عندك 100٪"; dish page shows "عندي ✓"; submitted a method → listed as "مستنية مراجعة" with a delete button; added the dish to the cart → shopping list "missing only" on → "عندك كل حاجة"; toggle off → the line with "عندي ✓" and the dish's use; no console errors. Not clicked in the browser: pick with filters, time / effort selects (the API side is covered by `FilterTests`).
**New decisions:** none.
**Issues / Blocked:** none. Known limit: opening a shared link with `have` and editing the chips saves those ids as your fridge.
**Next:** Task 3.9 — phase close and demo.

## 2026-12-12 — Task 3.7 React admin pages
**Phase / Task:** Phase 3 / Task 3.7 — Completed
**Done:** Admin screens for Phase 3. `Ingredients` page: add form, search, "untranslated only" (default on), one row per ingredient with its own state (Arabic / English name, staple, "counts as" picker, save enabled only when the row changed, row error). `Methods` page: status filter in the URL, plain-text steps (`white-space: pre-wrap`, never HTML), publish / reject buttons by status. `EditDish`: ingredient editor under the form for existing dishes (search to add, quantities, ↑ ↓ ✕, one save for the whole list, max 40). `Import`: "fill ingredients" button with its result. Shared `IngredientSearch` (not a `<form>`, so it can sit inside forms; Enter searches). All Phase 3 types added to `api/types.ts`.
**Files changed:** `client/src/{App.tsx,labels.ts,styles.css,api/types.ts}`, `client/src/components/{Layout.tsx,IngredientSearch.tsx}`, `client/src/pages/admin/{Ingredients,Methods,EditDish,Import}.tsx`, docs.
**Tests:** pages written from a written spec and reviewed. Fixed after review: name inputs `maxLength` 200 → 100 (the domain limit). Fixed after the browser check: user-written titles / steps got `dir="auto"` (English text showed the period on the wrong side), and steps lost `max-width` (English text looked centered). `npm run build` + `npm run lint` clean. Manual check against the test DB (`api-testdb`): edited an ingredient (Arabic name + "counts as") → saved, button disabled again; published a method → left the pending list; added an ingredient with an Arabic quantity to a dish → saved and still there after reload; import page shows the new section; no console errors. Not clicked: "fill ingredients" (would call the real TheMealDB; covered by API tests).
**New decisions:** none.
**Issues / Blocked:** none.
**Next:** Task 3.8 — React user pages.

## 2026-12-12 — Task 3.6 preparation methods (API)
**Phase / Task:** Phase 3 / Task 3.6 — Completed
**Done:** `PreparationMethod` entity (`Domain/Content`) with `Submit` (trim + length checks), `Publish`, `Reject`; plain text only, no editing (D-52). Configuration: user → cascade (deleted with the user), dish → restrict; indexes for the dish page, the pending limit and the admin queue. Migration `PreparationMethods` (one new table, nothing changed) created and applied to the dev DB, per Nour's new instruction. New `IUserDirectory` abstraction so Application can read display names without referencing Identity; it never returns emails. `PreparationMethodService`: dish page shows published methods plus the caller's own (any status, `isMine`); submit limited to 3 pending per user across dishes; delete own only (someone else's → the same 404, so ids cannot be probed); admin queue oldest first with publish / reject (reject also hides a published one).
**Files changed:** `src/Aklena.Domain/Content/{PreparationMethod,MethodStatus}.cs`, `src/Aklena.Application/Abstractions/{IAppDbContext,IUserDirectory}.cs`, `src/Aklena.Application/Content/{PreparationMethodService.cs,Dtos/MethodDtos.cs}`, `src/Aklena.Infrastructure/Identity/UserDirectory.cs`, `src/Aklena.Infrastructure/Persistence/{AppDbContext.cs,Configurations/PreparationMethodConfiguration.cs,Migrations/20261212095927_PreparationMethods*.cs,Migrations/AppDbContextModelSnapshot.cs}`, `src/Aklena.Api/Controllers/{PreparationMethods,AdminPreparationMethods}Controller.cs`, `src/Aklena.Api/Program.cs`, tests `Domain.Tests/Content/PreparationMethodTests.cs`, `Api.Tests/PreparationMethodsTests.cs`, docs.
**Tests:** entity, contract and stub first; tests written from the spec and the service drafted separately, in parallel (the service kept outside the repo and swapped in only after the red run); both reviewed. API: 14 of 18 red against the stub (the 4 green: two DataAnnotations 400s and the 401 / 403 checks; the 19-chars-after-trim case was red, so it really tests the entity's trim). Then all green: 339 passed (85 domain + 254 API), 0 warnings.
**New decisions:** none.
**Issues / Blocked:** none. Known limit: two submits at the same moment can pass the 3-pending check together (no lock); acceptable at this size.
**Next:** Task 3.7 — React admin pages.

## 2026-12-12 — Task 3.5 shopping list
**Phase / Task:** Phase 3 / Task 3.5 — Completed
**Done:** `ShoppingListService` + `GET /api/cart/shopping-list?have=`. One query joins the caller's cart (published dishes only) to the dish ingredient rows; lines are grouped in memory by main ingredient (D-54). Quantities are text, so each dish's line is listed under the ingredient instead of added up. A line is a staple when all its rows are staples (the ingredient or its main); staples are always "have" (D-48). Missing first, then by name. "Missing only" stays a client toggle, default on when the fridge has items (D-17, D-51).
**Files changed:** `src/Aklena.Application/Taste/ShoppingListService.cs`, `src/Aklena.Application/Taste/Dtos/CartDtos.cs`, `src/Aklena.Api/Controllers/CartController.cs`, `src/Aklena.Api/Program.cs`, `tests/Aklena.Api.Tests/ShoppingListTests.cs`, docs.
**Tests:** test file written from an exact spec; writing it caught an error in the spec (`ReturnToReview()` only works on a rejected dish) and used `Reject()`, like `CartTests`. 7 of 9 red against the stub (the 2 green: 400 for a bad `have`, 401 anonymous). Then 9/9. All: 313 passed (77 domain + 236 API), 0 warnings.
**New decisions:** none.
**Issues / Blocked:** none.
**Next:** Task 3.6 — preparation methods API (+ migration, applied per Nour's new instruction).

## 2026-12-12 — Task 3.4 fridge, time & effort filters
**Phase / Task:** Phase 3 / Task 3.4 — Completed
**Done:** `DishFilter` record replaces the growing parameter list of `ListDishesAsync` / `PickAsync`; `ParseIds` reads `have` / `ids` from the address (bad id, id <= 0 or more than 50 → 400). `maxMinutes` hides slow dishes and dishes with no prep time (D-50); `effort` filters exactly. With `have`, `FridgePercentsAsync` loads (dish, main id, staple) rows for the filtered dishes in one query and `FridgeMatch` gives the %; dishes with 0 % or no ingredient rows drop out; a stable `OrderByDescending` on % keeps the visitor name order or the user's ranking for ties (D-49). Pick uses the same filters (search still excluded) and skips dishes eaten in the last 24 hours while any other dish matches (D-53, closes the Task 2.5 open item). New public `GET /api/ingredients` for the fridge picker: main, non-staple, used by a published dish directly or through "counts as", most used first, max 20; `?ids=` returns named ingredients for saved chips.
**Files changed:** `src/Aklena.Application/Catalog/{DishFilter,CatalogQueries}.cs`, `src/Aklena.Application/Catalog/Dtos/{CatalogDtos,IngredientDtos}.cs`, `src/Aklena.Api/Controllers/{Dishes,Ingredients}Controller.cs`, `tests/Aklena.Api.Tests/FilterTests.cs`, docs.
**Tests:** contract first, test file written from an exact spec, reviewed. 16 of 23 red against the old behavior; the 7 green were the 6 validation cases (attributes and `ParseIds` already in the contract) and `Fridge_Ties_KeepPersonalRanking` (tie order already existed; after the change it proves the % sort keeps it). Then 23/23, stable over 3 more runs (pick is random). All: 304 passed (77 domain + 227 API), 0 warnings.
**New decisions:** none (D-49, D-50, D-53 implemented as approved).
**Issues / Blocked:** none. The fridge list ranks every matching dish in memory, like D-42; fine at today's size.
**Next:** Task 3.5 — shopping list.

## 2026-12-12 — Task 3.3 admin ingredients & dish ingredients
**Phase / Task:** Phase 3 / Task 3.3 — Completed
**Done:** Nour committed 3.2 (54f1e7b) and changed the way of working: commits and dev-DB migrations are now done during the task, and the next task starts when tests are green; Nour pushes. New `IngredientAdminService` + `AdminIngredientsController`: list (untranslated first, then most used), get, create, update with the full "counts as" rules (D-54): unknown main, main of a main, an ingredient that others count as, itself → 400; English name taken (database ignores case) → 409, checked before the save and again if the save hits the unique index. Dish ingredient list as its own resource `GET/PUT /api/admin/dishes/{id}/ingredients`, replaced in request order; rows are updated in place by position, because deleting and re-adding the same (DishId, Position) key in one save would make EF Core track two rows with one key. Public dish page now returns `Ingredients` with the Arabic name and quantity when present and the main id for fridge marks.
**Files changed:** `src/Aklena.Application/Catalog/{IngredientAdminService,CatalogQueries}.cs`, `src/Aklena.Application/Catalog/Dtos/{IngredientDtos,CatalogDtos}.cs`, `src/Aklena.Api/Controllers/{AdminIngredients,AdminDishes}Controller.cs`, `src/Aklena.Api/Program.cs`, `tests/Aklena.Api.Tests/AdminIngredientsTests.cs`, docs.
**Tests:** contract (DTOs, controllers, stub service) written first; the test file was written from an exact spec and reviewed. 17 of 20 red against the stub (the 3 green ones are auth and the `[MaxLength(40)]` check, which already existed). Then 20/20. All: 281 passed (77 domain + 204 API), 0 warnings.
**New decisions:** none. Plan deviations: dish ingredients are a separate resource instead of `AdminDishDto + Ingredients`; the PUT body is `{ items: [...] }` (a wrapper object so DataAnnotations can limit it to 40).
**Issues / Blocked:** none.
**Next:** Task 3.4 — fridge, time and effort filters.

## 2026-12-12 — Task 3.2 ingredients from TheMealDB
**Phase / Task:** Phase 3 / Task 3.2 — Completed
**Done:** Nour applied the `Ingredients` migration and committed 3.1 (a20bbdc). `TheMealDbClient` reads `strIngredient1..20` / `strMeasure1..20` through `[JsonExtensionData]` (no 40 properties), skipping blank and null pairs. New `IngredientImport` (Application) loads the stored ingredients a batch uses in one query and matches by English name ignoring case and extra spaces, so the admin's translation and staple mark survive a re-import; new names become untranslated ingredients saved with the dish. Import now fetches all meals first, then builds dishes with their ingredient rows; a too-long name or quantity fails that meal only. `POST /api/admin/imports/ingredients` fills imported dishes that have no ingredients; dishes that have any are never asked for. It stops at the first TheMealDB failure (502, nothing saved) because the client timeout is 10 s per call. Both save paths map a race on the unique indexes (new ingredient name, dish row) to 409, as the dish import already did. `FakeMealSource` moved to `tests/.../Infrastructure` so both import test classes share it.
**Files changed:** `src/Aklena.Infrastructure/MealDb/{MealDbModels,TheMealDbClient}.cs`, `src/Aklena.Application/Catalog/{ImportService,IngredientImport}.cs`, `src/Aklena.Application/Catalog/Dtos/{MealDto,ImportDtos}.cs`, `src/Aklena.Domain/Catalog/Ingredient.cs` (`CleanName` public), `src/Aklena.Api/Controllers/AdminImportsController.cs`, tests `IngredientImportTests.cs` (new), `Infrastructure/FakeMealSource.cs` (new), `ImportTests.cs`, `MealDb/TheMealDbClientTests.cs`, docs.
**Tests:** 10 new tests ran red first against stubs. After the implementation one race test failed for the wrong reason (expected 409, got 200): the test raced too early, while meals were being read and before the ingredient lookup, so the code correctly reused the ingredient. Rewritten with an EF `SaveChangesInterceptor` that runs the racing save just before this save. `FillIngredients_WhenAnotherFillSavesFirst_Returns409` was written after the implementation, so it was never red against a stub; its red evidence is the mutation check. Mutation check: making the `catch` always rethrow turns all three 409 tests into 500. All: 261 passed (77 domain + 184 API), 0 warnings.
**New decisions:** none. The result is `{ filled, failed, errors }` instead of the planned `{ filled, skipped, failed }`: "skipped" would need an extra count of dishes nobody acts on.
**Issues / Blocked:** none. Known limits: the fill stops at the first TheMealDB failure, so a blip on dish N throws away the work on dishes 1..N-1 (re-run; fine at today's size); a dish whose meal lists no ingredients is reported as an error on every run. Also: names that SQL Server sees as equal but .NET case-insensitive comparison does not (rare accent / culture cases) would hit the unique index and return 409 instead of reusing the ingredient.
**Next:** Task 3.3 — admin ingredients & dish ingredients.

## 2026-12-12 — Task 3.1 ingredient entities & database
**Phase / Task:** Phase 3 / Task 3.1 — Completed
**Done:** Nour approved D-46..D-54. Added `Ingredient` (names trimmed, at least one name, max 100, normalized `SearchText`, `IsStaple`, `CountAs` one level deep with `MainId = MainIngredientId ?? Id`), `DishIngredient` (key DishId + Position, free-text quantities) and `Dish.Ingredients`. `FridgeMatch.Percent` counts distinct non-staple main ids, rounds down, null when only staples. EF: filtered unique index on `NameEn` (case-insensitive by the DB collation), `NameAr` not unique, check constraint "has a name", dish → cascade, ingredient → restrict (also for "counts as"). Migration `Ingredients` created (two new tables, nothing changed in existing ones).
**Files changed:** `src/Aklena.Domain/Catalog/{Ingredient,DishIngredient,FridgeMatch,Dish}.cs`, `src/Aklena.Application/Abstractions/IAppDbContext.cs`, `src/Aklena.Infrastructure/Persistence/AppDbContext.cs`, `src/Aklena.Infrastructure/Persistence/Configurations/{Ingredient,DishIngredient}Configuration.cs`, `src/Aklena.Infrastructure/Persistence/Migrations/20261212092203_Ingredients{,.Designer}.cs`, `AppDbContextModelSnapshot.cs`, tests `Domain.Tests/Catalog/{IngredientTests,FridgeMatchTests}.cs`, `Api.Tests/Persistence/IngredientTablesTests.cs`, docs.
**Tests:** domain tests ran red first against stubs (15 failed), then green. The DB tests were written first but could not compile until the DbSets existed, so they were never seen failing. All: 247 passed (77 domain + 170 API), 0 warnings.
**New decisions:** none (D-46..D-54 approved).
**Issues / Blocked:** migration `Ingredients` waits for Nour to apply it to the dev DB. "An ingredient that others count as cannot itself count as another" needs a database query, so it is checked in Task 3.3's service, not in the entity (test `AdminIngredients_IngredientWithDependents_CannotCountAsAnother_Returns400` added to 3.3).
**Next:** Task 3.2 — ingredients from TheMealDB.

## 2026-12-12 — Phase 3 planned
**Phase / Task:** Phase 3 / planning
**Done:** Nour approved Phase 3 after the Phase 2 demo. Read FR-14..FR-17, design 4.2 / 4.4 / 4.5 and D-16 / D-17, and checked live TheMealDB data: each meal has up to 20 `strIngredient` / `strMeasure` pairs (Egyptian Fatteh: 15, quantities like "1/4 cup", "To taste"); `list.php?i=list` has 992 ingredient names, English only, no case duplicates, but many near-duplicates (6 singular / plural pairs such as Onion / Onions, Egg / Eggs, Tomato / Tomatoes, plus variants like Red Onions, Chopped Onion, Yellow Onion). Wrote the Phase 3 plan (Tasks 3.1–3.9 with endpoints, test names, review focus, file structure) and proposed D-46..D-54. D-54 ("counts as" a main ingredient) answers the near-duplicates, so `NameAr` is not unique. D-51 keeps D-17 (missing only by default when the user entered what they have). D-53 is the "pick skips dishes eaten today" question left open in Phase 2. The old Phase 3 line named the entity `DishVariant`; the plan uses `PreparationMethod`, the name in FR-14 and the UI (part of D-52).
**Files changed:** `docs/02-checklist.md`, `docs/03-decisions.md`, `docs/04-worklog.md`
**Tests:** none (docs only).
**New decisions:** D-46..D-54 proposed (Needs Decision).
**Issues / Blocked:** Task 3.1 waits for Nour's answer on D-46..D-54. Two migrations in this phase will need his approval before they touch the dev DB.
**Next:** Task 3.1 — ingredient entities and database.

## 2026-12-12 — Phase 2 closed
**Phase / Task:** Phase 2 / Task 2.7
**Done:** Phase 2 checks and demo. Nour committed Tasks 2.3–2.6 (5ba5dbc, 120ea5f, 4edf972, 50a027a).
- `dotnet build`: 0 warnings. `dotnet test`: 227 passed (61 domain, 166 API), 0 failed. `npm run build` and `npm run lint` clean.
- Demo on a recreated `Aklena_Tests` (5 Egyptian dishes added by the admin, a new user registered in the app):
  1. Visitor order by name: طعمية > فتة > كشري > محشي > ملوخية.
  2. Liked ملوخية and محشي, disliked طعمية (dish page buttons) → محشي > ملوخية > فتة > كشري > طعمية.
  3. Put فتة, كشري, محشي in the cart; "هناكله" on محشي → cart empty, undo bar counting down, محشي dropped to fourth (ملوخية > فتة > كشري > محشي > طعمية).
  4. Undo → "رجّعنا السلة زي ما كانت", cart back in the same order, محشي first again.
  5. Ate محشي again without undo → history shows it with date, time and "من السلة".
  6. Cooldown: one كشري meal from 3 days ago was inserted straight into `Aklena_Tests` (the app cannot go back in time). Cooldown 7 → كشري below فتة; set 1 in the settings page → ملوخية > كشري > فتة > محشي > طعمية. محشي stays low: eaten minutes ago, still inside one day.
- Servers and LocalDB stopped afterwards.
**New decisions:** none.
**Issues / Blocked:** open for Nour: should "اختارلي" skip dishes still inside the cooldown when others are available (today it can return a dish eaten minutes ago when 5 or fewer dishes are left)? Other known limits are in the Task 2.3–2.6 entries (same-moment requests, cart cap after undo, in-memory ranking size, token rejected for reasons other than expiry).
**Next:** Phase 3 — waits for Nour's approval.

## 2026-12-12 — Taste, cart and history pages
**Phase / Task:** Phase 2 / Task 2.6
**Done:**
- Dish page (`components/TasteButtons.tsx`): 👍 / 👎 (`aria-pressed`; pressing the active one clears it) and add to / remove from cart. Visitors see a "log in" link that comes back to the dish. Buttons are disabled while a request runs, so a double click sends one request (the races noted in Tasks 2.3 and 2.4).
- Browse: "🎲 اختارلي" (logged in) picks with the current region / country and opens the dish; a line says the list follows the user's taste.
- `/cart`: list, remove, "هناكله" → a bar at the bottom with "تراجع (30…0)"; it hides itself at 0. The countdown runs on the browser's clock from when the answer arrives (the two clocks can differ); the server decides, and a late undo shows "time is up".
- `/history` (paged, Arabic date and time) and `/settings` (cooldown 1–60, checked by the browser and by the server). The three pages need login (`auth/RequireLogin.tsx`); the header shows السلة / أكلت إيه / الإعدادات.
- `Layout` remounts the page when the user logs in or out (`<Outlet key={role}>`), so the list reloads ranked or by name.
- `AuthProvider` logs out when the token expires (the point raised in Task 2.5). `api/client.ts` allows `DELETE`.
**Files changed:** `client/src/{App.tsx,labels.ts,styles.css}`, `client/src/api/{client,types}.ts`, `client/src/auth/{AuthProvider.tsx,session.ts,RequireLogin.tsx}`, `client/src/components/{Layout,TasteButtons}.tsx`, `client/src/pages/{Browse,DishDetails,Cart,History,Settings}.tsx`, `docs/*`
**Tests:** `npm run build` and `npm run lint` clean. Manual check on a freshly recreated `Aklena_Tests` with 4 dishes and a new test user: like (and press again to clear) survives a reload; like كشري + dislike ملوخية + طعمية in the cart → order كشري > طعمية > فتة > ملوخية; eat → bar counts down → undo puts the cart back in the same order; eat again and wait 30 s → bar gone, history shows the meal, كشري drops to third; 15 picks never returned ملوخية; settings 61 refused by the browser, 3 saved; /cart while logged out → login; logging in and out reloads the list with and without the token; a token that expires 10 s later logs the user out on time. No console errors. No backend change, so `dotnet test` was not re-run.
**New decisions:** none.
**Issues / Blocked:** still open from Task 2.5: the pick can return a dish eaten minutes ago when 5 or fewer dishes are left (seen in the manual check: كشري came up). Nour to decide.
**Next:** Task 2.7 — phase close and demo.

## 2026-12-12 — Personal ranking and pick
**Phase / Task:** Phase 2 / Task 2.5
**Done:**
- `GET /api/dishes`: visitors still get the Arabic-name order in SQL. A logged-in user gets every matching dish (same filters and search) ranked in memory with `RankingCalculator.Score` and their cooldown (D-41, D-42), then the page is cut with the same paging rules (new `Paging.ToPagedResult` for in-memory lists; both share one page clamp). Equal scores keep the Arabic-name order because the database sorts by name first and `OrderByDescending` is a stable sort.
- `GET /api/dishes/pick?region&cuisineId` [Authorize]: random among the top 5 after the filters, disliked dishes removed first (D-45); 404 when nothing is left. No search parameter, as in the plan.
- `GET /api/dishes/{id}`: adds `MyLiked` and `InCart` (null / false for visitors).
- `TasteSignals` (Application/Taste) loads one user's reactions, meal counts and last meal, interest and cooldown in four small queries; `User.IdOrNull()` lets public endpoints see a logged-in caller.
**Files changed:** `src/Aklena.Application/Catalog/CatalogQueries.cs`, `src/Aklena.Application/Catalog/Dtos/CatalogDtos.cs`, `src/Aklena.Application/Common/Paging.cs`, `src/Aklena.Application/Taste/TasteSignals.cs`, `src/Aklena.Api/{Auth/CurrentUser.cs,Controllers/DishesController.cs,Program.cs}`, `tests/Aklena.Api.Tests/RankedCatalogTests.cs`, `tests/Aklena.Api.Tests/Infrastructure/TestData.cs` (optional `nameEn`), `docs/*`
**Tests:** 11 new; 9 failed first; `List_Anonymous_StillByArabicName` passed early on purpose (it guards today's behavior) and `Pick_NothingMatches_Returns404` passed early because the route did not exist. First full run: 2 failures, both in the new tests: a tuple holding a list compared by reference, and the pick tests used country id 1, which `AppDbContextTests` also uses. Fixed in the tests (countries 4, 5, 6). `dotnet test`: 227 passed (61 domain, 166 API), 0 failed; the ranking tests passed 3 more runs in a row. `dotnet build`: 0 warnings. LocalDB stopped after the run.
**New decisions:** none. Nour approved Task 2.4's choices (2026-12-12); the cart-cap gap from undo stays as is unless he says otherwise.
**Issues / Blocked:** the pick ignores the cooldown when 5 or fewer dishes are left after the filters, so a dish eaten an hour ago can come up (Nour to decide). An expired or invalid token on the public list and details gets the visitor view, not a 401. Logged-in search results are ordered by ranking, not by how well the name matches. A token for a user that no longer exists now gets a ranked list with no taste data (no error). A logged-in list loads every matching dish to rank it (D-42); fine for hundreds of dishes, to revisit if the catalog grows into the thousands.
**Next:** Task 2.6 — React screens for the taste features.

## 2026-12-12 — Cart, meals and undo
**Phase / Task:** Phase 2 / Task 2.4
**Done:** `GET /api/cart`, `PUT`/`DELETE /api/cart/{dishId}`, `POST /api/cart/{dishId}/eat`, `POST /api/meals/{id}/undo`, `GET /api/meals` (paged history), all for any logged-in user. `CartService` and `MealService` in `Application/Taste`.
- Cart: newest first; only published dishes are shown and counted toward the limit of 30 (D-45); adding a dish that is already there does nothing (204), even when the cart is full. A real add counts interest at most once per dish per UTC day (D-43), in the same save as the item.
- "We'll eat it": the dish must be in the cart and still published. The meal (with the cart's dish ids, newest first) is added and the cart rows removed in one `SaveChanges`, so a failure leaves both as they were.
- Undo: 30 s by the server clock, inclusive (`MealLog.UndoWindow`, `CanUndo`); same constant gives `UndoUntilUtc`. Removes the meal and puts back the snapshot's dishes in one save, skipping dishes already back in the cart (would break the key) or no longer published. Undo does not count interest.
- History: own meals, newest first, stable order for paging; dishes rejected later still appear (name falls back to `NameEn`).
- Tests move time with `TestClock` on a second host made by `WithWebHostBuilder` (same test DB), so the shared `ApiFactory` keeps the real clock. The next-day interest case seeds yesterday's date instead of moving the clock.
- Nour committed Task 2.3 (5ba5dbc) before the shared files were edited, so each task has its own commit.
**Files changed:** `src/Aklena.Domain/Taste/{CartItem,MealLog}.cs`, `src/Aklena.Application/Taste/{CartService,MealService}.cs`, `src/Aklena.Application/Taste/Dtos/CartDtos.cs`, `src/Aklena.Api/Controllers/{CartController,MealsController}.cs`, `src/Aklena.Api/Program.cs`, `tests/Aklena.Api.Tests/{CartTests,MealTests}.cs`, `tests/Aklena.Api.Tests/Infrastructure/TestClock.cs`, `docs/*`
**Tests:** 21 new test cases; 18 failed first (no routes); 3 "returns 404" cases passed early because the routes did not exist. Then all passed. `dotnet test`: 216 passed (61 domain, 155 API), 0 failed. `dotnet build`: 0 warnings. LocalDB stopped after the run.
**New decisions:** none (details above follow D-20, D-43, D-44, D-45).
**Issues / Blocked:** two requests at the same moment can still give a 500: two first adds of the same dish (key), two undos of the same meal, or an add racing an undo. Two adds at once could also reach 31 dishes. The client will disable its buttons while a request runs (Task 2.6); a database-level guard is not worth it yet. Undo can also take the cart past 30 (D-45): eat from a full cart, add new dishes within 30 s, then undo; and the limit counts only published dishes, so stored rows can pass 30 after a dish is rejected. Left as is for now; Nour to decide.
**Next:** Task 2.5 — ranked browse and pick-for-me.

## 2026-12-12 — Reactions and settings
**Phase / Task:** Phase 2 / Task 2.3
**Done:** Nour applied `TasteAndCart` to the dev DB. `PUT`/`DELETE /api/dishes/{id}/reaction` (like, dislike, clear) and `GET`/`PUT /api/me/settings` (cooldown 1–60), all for any logged-in user. `ReactionService` and `SettingsService` in `Application/Taste`; `User.Id()` reads the id from the token's `sub`. Every query is limited to the caller's rows. A missing `liked` or `cooldownDays` is a 400 (nullable + `[Required]`). New test helper `TestData`: a real user in the database with a client logged in as them, and a dish; Tasks 2.4 and 2.5 reuse it.
**Files changed:** `src/Aklena.Api/{Auth/CurrentUser.cs,Controllers/ReactionsController.cs,Controllers/SettingsController.cs,Program.cs}`, `src/Aklena.Application/Taste/{ReactionService,SettingsService}.cs`, `src/Aklena.Application/Taste/Dtos/TasteDtos.cs`, `tests/Aklena.Api.Tests/{ReactionTests,SettingsTests}.cs`, `tests/Aklena.Api.Tests/Infrastructure/TestData.cs`, `docs/*`
**Tests:** 16 new test cases; 13 failed first (no routes); the three 404 cases passed early because the route did not exist. Then all passed. `dotnet test`: 195 passed (61 domain, 134 API), 0 failed. `dotnet build`: 0 warnings. LocalDB stopped after the run.
**New decisions:** none.
**Issues / Blocked:** a token stays valid after its user is deleted (known since Task 1.4); such a token would now get a 500 on these endpoints because the user row is missing. There is no way to delete a user yet, so it cannot happen today. Two first-time `PUT`s for the same dish at the same moment could also hit the key and return 500; the client will disable the button while a request runs (Task 2.6).
**Next:** Task 2.4 — cart, "we'll eat it", undo, history.

## 2026-12-12 — Taste tables
**Phase / Task:** Phase 2 / Task 2.2
**Done:** `DishReaction`, `CartItem`, `MealLog` (+ `MealLogSource`), `DishInterest`, `UserSettings` in `Domain/Taste`; one EF configuration each; 5 new `DbSet`s on `IAppDbContext`. Composite keys (UserId, DishId) on reactions, cart and interest; `MealLog.ClearedCart` is a JSON column; indexes on MealLogs (UserId, EatenAtUtc) and (UserId, DishId). Deleting a user deletes their rows; dishes are protected (Restrict). Migration `TasteAndCart` **created, not applied to the dev database**; it only adds tables and indexes.
**Files changed:** `src/Aklena.Domain/Taste/*`, `src/Aklena.Application/Abstractions/IAppDbContext.cs`, `src/Aklena.Infrastructure/Persistence/{AppDbContext.cs,Configurations/*,Migrations/*TasteAndCart*,Migrations/AppDbContextModelSnapshot.cs}`, `tests/Aklena.Api.Tests/Persistence/TasteTablesTests.cs`, `tests/Aklena.Domain.Tests/Taste/UserSettingsTests.cs`, `docs/*`
**Tests:** 3 database tests failed first (pending model changes, no tables), then passed after the migration. `dotnet test`: 179 passed (61 domain, 118 API), 0 failed. `dotnet build`: 0 warnings.
**New decisions:** none. `CooldownDays` gets its default (7) from C#, not from the database, to avoid an EF warning about default values.
**Issues / Blocked:** Nour must apply `TasteAndCart` to the dev DB before the app is run against it. Nour's first try failed with LocalDB error 50 ("SQL Server process failed to start"): the instance had been started from the coding tool's own process, which this machine keeps separate from Nour's terminal, so his side saw it as stopped and could not start a second copy. Fixed by `sqllocaldb stop MSSQLLocalDB` on the tool's side; from now on the tool stops LocalDB after running tests. No database or file was changed.
**Next:** Task 2.3 — reactions and settings.

## 2026-12-12 — Ranking calculator
**Phase / Task:** Phase 2 / Task 2.1
**Done:** Nour approved D-41..D-45. `DishSignals` and `RankingCalculator` in `Domain/Taste`: preference (1.0 unknown … 2.75), recency (straight line 0 → 1 over the cooldown, 1 if never eaten, a future date counts as just eaten), score = preference × recency, disliked = -1. Pure code, no database.
**Files changed:** `src/Aklena.Domain/Taste/{DishSignals,RankingCalculator}.cs`, `tests/Aklena.Domain.Tests/Taste/RankingCalculatorTests.cs`, `docs/*`
**Tests:** 10 tests (22 cases with the theories) failed first against empty methods, then passed. `dotnet test`: 175 passed (60 domain, 115 API), 0 failed. `dotnet build`: 0 warnings.
**New decisions:** none (D-41..D-45 approved).
**Issues / Blocked:** `Score` checks the cooldown even for a disliked dish, so a bad cooldown always throws the same way. Ties (for example every dish eaten today scores 0) are broken by Arabic name in Task 2.5, not here.
**Next:** Task 2.2 — taste entities and database.

## 2026-12-12 — Phase 1 closed, Phase 2 planned
**Phase / Task:** Phase 1 close / Phase 2 planning
**Done:** Phase 1 demo on a clean `Aklena_Tests` (Egypt import, review, publish, Arabic search, dish page, guards for visitors and normal users). Nour pushed, approved D-33 and D-37..D-40, and approved Phase 2. Phase 2 detailed in `02-checklist.md`: 7 tasks with signatures, endpoints and test names. New proposed decisions D-41..D-45.
**Files changed:** `docs/*` only.
**Tests:** none (docs only).
**New decisions:** D-41..D-45 (Needs Decision).
**Issues / Blocked:** Task 2.1 waits for D-41 (weights). Task 2.2's migration will need Nour's approval before it is applied to the dev DB.
**Next:** Nour reviews the Phase 2 plan and D-41..D-45, then Task 2.1 — ranking.

## 2026-12-12 — Review fixes
**Phase / Task:** Phase 1 / Task 1.12
**Done:** reviewed the 8 unpushed commits (Tasks 1.5–1.12) and fixed all 5 findings. (1) Two imports of the same country at once: the slower one now gets 409 with a clear message instead of 500; the unique index already kept the data clean. New `ConflictException` → 409. (2) The `https` launch profile broke the client: Development no longer redirects to https (D-38). (3) The admin form asks before reject / return-to-review throw away typed changes. (4) A page past the end returns the last page (D-39). The import conflict is D-40. (5) "Try again" shows loading again instead of the old error. The import page has an Arabic message for 409.
**Files changed:** `src/Aklena.Application/Common/{ConflictException,Paging}.cs`, `src/Aklena.Application/Catalog/ImportService.cs`, `src/Aklena.Api/{Program.cs,ErrorHandling/ProblemDetailsExceptionHandler.cs}`, `client/src/api/useApi.ts`, `client/src/pages/admin/{EditDish,Import}.tsx`, `tests/Aklena.Api.Tests/**`, `docs/*`
**Tests:** 5 new tests failed first (the import one returned 500, as found), then passed; 1 existing test changed on purpose. `List_HugePage_IsEmpty` became `List_HugePage_ReturnsLastPage` because the behaviour changed on purpose; it still sends `int.MaxValue`. `dotnet test`: 153 passed (38 domain, 115 API), 0 failed, 0 warnings. `npm run build` and `npm run lint` clean. Checked in a browser on `Aklena_Tests`: `?page=99` shows "page 2 of 2" with dishes; editing then rejecting asks first and cancel keeps the text; rejecting with no edits does not ask; "try again" after the API came back showed loading, then 20 dishes.
**New decisions:** D-38, D-39, D-40 (implemented; Nour to confirm). They were logged after the code, not before.
**Issues / Blocked:** none
**Next:** Nour reviews and commits these fixes, pushes, then the Phase 1 demo.

## 2026-12-11 — Phase 1 checks
**Phase / Task:** Phase 1 / Task 1.12
**Done:** final checks. Tasks 1.5–1.11 were built and committed locally while Nour was away, on Nour's instruction; none is reviewed yet.
**Tests:** `dotnet test`: 148 passed (38 domain, 110 API), 0 failed. `npm run build` and `npm run lint` clean. No known vulnerable NuGet or npm packages.
**Manual flow (on `Aklena_Tests`, not the dev database):** imported Egypt, Japan and Italy. Shakshuka went through the admin pages from start to end: stopped without an Arabic name, named, published, then found by searching `شكشوكه`. Nine other dishes (four Egyptian) were named and published by a script calling the API, not through the pages.
**Needs Decision:** D-33 and D-37 (both implemented); Phase 1 demo and Phase 2 approval.
**Next:** Nour reviews and pushes, then the demo.

## 2026-12-11 — React admin
**Phase / Task:** Phase 1 / Task 1.11
**Done:** admin pages: import by country, dishes by status, and one form to add, edit, publish, reject and return to review. Visitors are sent to login and normal users to the home page; the API enforces the role either way.
**Files changed:** `client/src/**`, `docs/*`
**Tests:** no new API code. `npm run build` and `npm run lint` clean. Checked by hand in a browser on `Aklena_Tests`: publishing without an Arabic name is stopped, a published dish is found by Arabic search, reject and return work, a fake YouTube address is refused, importing twice adds nothing new.
**New decisions:** none. The list page covers all three statuses, so it is named `DishList` instead of `PendingList`.
**Issues / Blocked:** closing or reloading the browser tab during an import cancels it and nothing is saved. Moving to another page inside the app does not cancel it.
**Next:** Task 1.12 — phase close.

## 2026-12-11 — React browse
**Phase / Task:** Phase 1 / Task 1.10
**Done:** Arabic, right-to-left web client: browse (region, country, search, paging kept in the address), dish page with the YouTube player, login and register. The API accepts calls from the client address in config only (CORS).
**Files changed:** `client/**`, `src/Aklena.Api/{Program.cs,appsettings.Development.json}`, `tests/Aklena.Api.Tests/CorsTests.cs`, `README.md`, `docs/*`
**Tests:** 5 CORS tests; 4 failed first, then all passed. `dotnet test`: 148 passed, 0 failed. `npm run build` and `npm run lint` clean. The client has no automated tests yet. Checked by hand in a browser (desktop and phone size) on 38 real dishes in `Aklena_Tests`: filters, Arabic search, dish page, video, missing dish, wrong password, register.
**New decisions:** none. Added packages: `react-router-dom` (pages), `@fontsource/*` (fonts served by us, no outside request).
**Trade-off:** the token is in `localStorage`. Any script running on the page could read it, so no third-party scripts may be added without revisiting this.
**Issues / Blocked:** one meal failed to import because TheMealDB took more than 10 s; importing again added only that one. Its images can also load slowly.
**Next:** Task 1.11 — React admin.

## 2026-12-11 — Public browse
**Phase / Task:** Phase 1 / Task 1.9
**Done:** cuisines, dish list (region, cuisine, search, paging) and dish details, open to visitors. Only published dishes are ever returned.
**Files changed:** `src/**`, `tests/Aklena.Api.Tests/PublicCatalogTests.cs`, `docs/*`
**Tests:** 21 new tests; 19 failed first (the two 404 cases passed because the route did not exist), then all passed. `dotnet test`: 143 passed, 0 failed.
**New decisions:** D-37; Nour to confirm.
**Issues / Blocked:** none
**Next:** Task 1.10 — React browse.

## 2026-12-11 — Admin review
**Phase / Task:** Phase 1 / Task 1.8
**Done:** list, get, create, update, publish, reject and return-to-review, all Admin only. A published dish cannot lose its Arabic name (FR-04). Dates are returned with a UTC mark. Enums are sent as names.
**Files changed:** `src/**`, `tests/**`, `docs/*`
**Tests:** 30 new tests; 29 failed first (the 404 one passed because the route did not exist), then all passed. `dotnet test`: 122 passed, 0 failed. No schema change.
**New decisions:** D-33 implemented as recommended; Nour to confirm.
**Issues / Blocked:** none
**Next:** Task 1.9 — public browse.

## 2026-12-11 — Import
**Phase / Task:** Phase 1 / Task 1.7
**Done:** `POST /api/admin/imports/themealdb` (Admin only). New meals become `PendingReview` dishes; known ones are skipped; a failed meal is reported and the rest continue. Non-https images and non-YouTube videos are dropped, not stored.
**Files changed:** `src/**`, `tests/Aklena.Api.Tests/**`, `docs/*`
**Tests:** 10 new tests failed first, then passed. `dotnet test`: 92 passed, 0 failed.
**New decisions:** none
**Issues / Blocked:** meals are fetched one by one. If TheMealDB stops answering half way, each remaining meal waits for its 10 s timeout. Acceptable for an admin-only action; revisit if it happens.
**Next:** Task 1.8 — admin review.

## 2026-12-11 — TheMealDB client
**Phase / Task:** Phase 1 / Task 1.6
**Done:** `IMealSource` and `TheMealDbClient`. Network errors, timeouts, error statuses (4xx too, for example rate limiting) and unexpected bodies all become `UpstreamUnavailableException` (502).
**Files changed:** `src/Aklena.Application/**`, `src/Aklena.Infrastructure/MealDb/*`, `src/Aklena.Api/Program.cs`, `src/Aklena.Api/appsettings.json`, `tests/Aklena.Api.Tests/MealDb/*`, `docs/*`
**Tests:** 13 new tests failed first, then passed. `dotnet test`: 82 passed, 0 failed.
**New decisions:** none
**Issues / Blocked:** none
**Next:** Task 1.7 — import.

## 2026-12-11 — Errors
**Phase / Task:** Phase 1 / Task 1.5
**Done:** every error is now a ProblemDetails, including empty 401/403/404 responses. Unexpected errors return a plain 500 and are logged on the server. Register saves the user and the role in one transaction. Nour asked for the rest of Phase 1 to continue without waiting: one local commit per task, no push, no dev database changes, review afterwards.
**Files changed:** `src/Aklena.Api/**`, `src/Aklena.Application/Common/*`, `tests/Aklena.Api.Tests/**`, `docs/*`
**Tests:** 8 new tests failed first, then passed. `dotnet test`: 69 passed, 0 failed. Live check with a missing database: 500 without details, full error in the server log.
**New decisions:** none
**Issues / Blocked:** none
**Next:** Task 1.6 — TheMealDB client.

## 2026-12-11 — Auth
**Phase / Task:** Phase 1 / Task 1.4
**Done:** register and login, 7-day JWT (`sub`, `role`), account lockout, `AdminSeeder` at startup, `SeedRoles` migration (**created, not applied to the dev database**). Nour applied `InitialCatalog` to the dev database. The API does not start without a strong `Jwt:Key`.
**Files changed:** `src/Aklena.Api/**`, `src/Aklena.Infrastructure/**`, `tests/Aklena.Api.Tests/**`, `README.md`, `docs/*`
**Tests:** 17 auth tests failed first, then passed. `dotnet test`: 60 passed, 0 failed. Live check on `Aklena_Tests`: 201, 409, 400, 200 and 401 as specified.
**New decisions:** D-36 (Approved)
**Issues / Blocked:** `Microsoft.Bcl.Cryptography` is pinned to 10.0.16 (CVE-2026-128145); the local .NET runtime 10.0.12 has the same issue and should be updated to 10.0.16. A token stays valid until it expires, even if the user's role changes. LocalDB can be held by another terminal; it frees itself after about 5 idle minutes.
**Next:** apply `SeedRoles`, set user-secrets, then Task 1.5 — errors and validation.

## 2026-12-11 — Database
**Phase / Task:** Phase 1 / Task 1.3
**Done:** `AppDbContext` (Identity + catalog), configurations, 195 seeded cuisines, `InitialCatalog` migration (**created, not applied to the dev database**). `SearchText` is refreshed on every save. `AppUser.DisplayName` added now so Task 1.4 needs no extra migration. `dotnet-ef` is a local tool (`dotnet-tools.json`); run `dotnet tool restore` after cloning.
**Files changed:** `dotnet-tools.json`, `src/Aklena.Application/**`, `src/Aklena.Infrastructure/**`, `src/Aklena.Api/**`, `tests/Aklena.Api.Tests/**`, `README.md`, `docs/*`
**Tests:** 6 database tests failed first (no tables), then passed. `dotnet test`: 43 passed, 0 failed. `dotnet build`: 0 warnings, 0 errors. The suite recreates `Aklena_Tests` on each run and refuses to touch any other database.
**New decisions:** D-34, D-35 (Approved)
**Issues / Blocked:** packages are 10.0.16 because 10.0.12 has known vulnerabilities (NuGet audit). TheMealDB's `strArea` is often null or inconsistent; Task 1.6 should read `strCountry`. Only 63 of the 195 countries have meals today, so Task 1.9 should consider listing only cuisines with published dishes. `DateTime` values load from SQL Server without a UTC kind; handle this before any date is returned by the API.
**Next:** commit, apply the migration, then Task 1.4 — auth.

## 2026-12-11 — Catalog domain
**Phase / Task:** Phase 1 / Task 1.2
**Done:** `Dish`, `Cuisine` and enums; publish/reject rules; `ArabicNormalizer`; `VideoUrl`; `DomainException`. `Status`, `VideoUrl`, `SearchText` and `PublishedAtUtc` have private setters, so they change only through the `Dish` methods. `Reject()` also works on a published dish and clears `PublishedAtUtc`.
**Files changed:** `src/Aklena.Domain/**`, `tests/Aklena.Domain.Tests/**`, `docs/02-checklist.md`, `docs/03-decisions.md`, `docs/04-worklog.md`
**Tests:** 36 domain tests failed first (empty methods), then passed. `dotnet test`: 37 passed, 0 failed. `dotnet build`: 0 warnings, 0 errors.
**New decisions:** D-33 (Needs Decision)
**Issues / Blocked:** `RefreshSearchText()` must be called after a name changes; handle it in one place in Task 1.3 so it cannot be forgotten. `NameAr` can still be cleared on a published dish through its setter; Task 1.8 `PUT` must block that (FR-04). `VideoUrl.IsValid` accepts any YouTube path, so the embed in Task 1.10 must extract the video id, not embed the raw URL.
**Next:** review + commit, then Task 1.3 — database.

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

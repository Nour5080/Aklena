# Aklena — Mobile App (design)

**Status:** Approved by Nour, 2026-12-22. In progress: the checks of §8 passed on a phone (results there).
**Decisions:** D-102 (the app), D-103 (renewing the login). Tasks: Phase 6 in `02-checklist.md`.
**Phase:** 6, after Phase 4 (demo) and Phase 5 (deployment).

## 1. Intent
Nour wants Aklena as a real Android app: installed from an APK, with native screens, not the website in a wrapper. The reason beyond that was not stated; this design assumes home use plus a portfolio piece, the two purposes of the project (D-01).

## 2. Goals / Non-goals / Anti-goals
**Goals**
- Everything a user does on the web today works in the app, in Arabic, right to left, with the approved look (D-69).
- The app talks to the same API with the same account: a cart filled on the web is there in the app.
- An APK that home members can install, at no cost (D-64).

**Non-goals (first version)**
- Admin pages: they stay on the web.
- iPhone build. The code would mostly carry over; building and installing it is a separate decision. iPhone users keep the website.
- Google Play (a one-time fee, and a new personal account needs 12 testers for 14 days).
- Notifications, offline use, home screen widgets, English UI.

**Anti-goals (failure even if it works)**
- A party guest has to install something. Guests keep joining from the browser with a name (D-08).
- A home member who has the app taps a party link, lands in the browser as a guest, and the meal is missing from their history (FR-22).
- The web and the app disagree about a rule. Rules stay in the API; the app only shows them.

## 3. Constraints
- Free only (D-64). Nothing that needs a card.
- React Native is new to Nour and React is still recent: small tasks, each one explained.
- Every user-facing feature from now on is built twice, on the web and in the app. This is the real price of the choice.
- An installed APK does not update itself. After the first release, API changes must keep old APKs working: add fields, do not rename or remove them. Nour sends each new APK by hand; the app shows its version number in the settings and does not check for a newer one.
- **What Phase 5 has to give:** HTTPS addresses for the website and the API that will not change, WebSockets (for the live party), and a website that can serve `/.well-known/assetlinks.json`. Both addresses are written inside the APK: if one changes, everyone needs a new APK.

## 4. Approaches considered
| Approach | Good | Cost | Result |
|---|---|---|---|
| Installable website (PWA) | least work, one code base | not an APK | Rejected by Nour: needs an APK |
| APK around the website (TWA, Capacitor) | reuses every screen | still web screens | Rejected by Nour: wants native |
| Kotlin + Compose | pure Android, strongest for an Android job | new language, nothing reused, Android only | Not chosen |
| .NET MAUI | C#, could share the DTOs | new UI framework, nothing reused from the React client | Not chosen |
| **React Native + Expo** | real Android views, same language and React ideas as `client/`, iPhone possible later | all screens rewritten; two tools have to be proven first (§8) | **Chosen by Nour, 2026-12-22** |

## 5. What the user gets

### 5.1 Navigation
Five tabs at the bottom, right to left. The cart tab carries the count.

```
┌──────────────────────────────┐
│     هناكل إيه النهارده؟       │
│            كشري              │
│     مصر · 45 دقيقة · عادي     │
│                              │
│        ( صينية الأطباق )       │
│       ›   [ اختارلي ]   ‹      │
│                              │
│  [حطه في السلة]  المكونات…     │
├──────────────────────────────┤
│ حسابي  السلة②  اللمّة  الأطباق  الرئيسية │
└──────────────────────────────┘
```

| Tab | Screens |
|---|---|
| الرئيسية | the tray with the top 5 dishes, "اختارلي" |
| الأطباق | list, search, filters, fridge (`عندي إيه في التلاجة؟`), dish page |
| اللمّة | start a party, join with a link, the party room, choosing dishes inside a party |
| السلة | cart, shopping list, "هناكله", undo |
| حسابي | history, settings, password, log out of all devices; login and register for a visitor |

### 5.2 Behavior
The web client is the reference: same endpoints, same Arabic texts, same rules. Only the differences are listed here.

| Topic | In the app |
|---|---|
| Visitor | Can browse, open dishes and join a party, as on the web. Cart, history, settings, "اختارلي" and starting a party ask for a login |
| Dish list | 9 at a time, more on scroll (D-84). Back returns to the same place; the navigator keeps the screen alive, so the web's scroll code is not copied |
| Tray | Also turns with a swipe. With "remove animations" on in Android it jumps instead of spinning |
| Dish video | Opens in the YouTube app or the browser. No player inside the app in the first version |
| Fridge | With an account: from the account (D-82). A visitor's is in memory and gone when the app closes (as D-83) |
| Undo | The 30 second countdown uses a deadline, so leaving the app and coming back shows the right number |
| Share a party | Android's share sheet (WhatsApp and others) and a copy button. The link is the **website** address, so it works for someone without the app |
| Open a party link | Opens the app when it is installed (Android App Links), otherwise the website. There is also a field to paste a link |
| Join from the app | Logged in: one tap, as a registered participant. Not logged in: a name, as a guest, or log in first and come back to the same party |
| Live party | Same hub and same "something changed, load again" (D-62). Android stops connections in the background, so coming back to the app reconnects and reloads |
| No connection | A clear message with "جرّب تاني". No offline data |
| Back button | Closes an open dialog first, then goes back a screen |

### 5.3 Session
- The token is kept in `expo-secure-store` (encrypted with Android's Keystore), never in plain storage. A guest's party token too.
- A 401 to the current login token logs out, as on the web: a screen that needs an account then shows the login, and a public one shows the visitor view. A refused **party** token never logs anyone out.
- A guest's party token is removed when it expires or is refused, so a guest can still see the result after the party closes. Logging out removes all of them, as on the web (D-98).
- **Token life:** 7 days for a user, 2 hours for an admin (D-75). The app renews a user's token while it is in use (D-103).

## 6. How it is built
- **Place:** a new folder `mobile/` with its own `package.json`. `client/` keeps its place and its install.
- **Base:** Expo with TypeScript and Expo Router (a screen is a file, close to the routes in `App.tsx`). Use the latest **stable** Expo SDK on the day it starts, not a beta (today 58 is stable and 59 is in beta).
- **Code taken from the web:** `api/types.ts`, `labels.ts`, `youtube.ts`, `photoSize.ts`, the Arabic error texts and `needsOf` are copied to `mobile/src/shared/`, each with a line naming its original. `client.ts`, `session.ts`, `party.ts` and the providers are **adapted**, because they use the browser's storage and Vite's settings. Pages, components and CSS are rewritten.
  - *Alternative:* one shared package with npm workspaces. No copies to keep in step, but it changes how the web client is installed and built. Worth it only if the copies start to drift.
- **Look:** the colors of `base.css`, the plate, tray and cloth pictures of `client/src/assets`, and the same fonts (Lalezar, IBM Plex Sans Arabic) as app fonts.
- **Right to left:** forced for the whole app by the `expo-localization` plugin (`forcesRTL`), whatever the phone's language.
- **Packages expected:** `expo-router`, `expo-secure-store`, `expo-localization`, `expo-font`, `expo-image`, `react-native-reanimated`, `react-native-svg` (our own icons), `expo-clipboard` (copy the party link), `@microsoft/signalr`. Only if the first task shows it is needed: `react-native-url-polyfill`, `expo-build-properties`. Anything else is a new decision.
- **Settings:** the API address and the website address come from the build profile. They are public. No secret goes into the app: anyone can open an APK and read it.
- **App id:** `io.github.nour5080.aklena`. It cannot change after the first install without becoming a different app.

### API and web changes
- One new endpoint: `POST /api/auth/renew` (D-103).
- CORS stays as it is: it is a browser rule and does not apply to a native app.
- The website gets one public file, `/.well-known/assetlinks.json`, so Android trusts the app with party links.

## 7. Security
- The keystore signs the APK. Whoever has it can publish an "update" of Aklena; if it is lost, everyone must uninstall and install again. It is made on this computer and never goes into the repo; Nour keeps a second copy somewhere else, because no server has one.
- The release APK talks HTTPS only. Plain HTTP is allowed in the **development** build only.
- During development the phone reaches the API through the USB cable (`adb reverse tcp:5095 tcp:5095`): on the phone, `localhost:5095` is the computer. So the API stays closed to the network, and Windows Firewall is not touched.
- A party code from a link is checked (22 characters, base64url) before it is used in a request, and only links to our own website address are accepted.
- Outside links (YouTube, photo credits) open only when they are `https`.

## 8. First task: prove it, or stop
The first task is a small build on Nour's phone, with no real design. **If a check has no fix or fallback, work stops and Nour decides again.**

| Check | Why it is in doubt | If it fails |
|---|---|---|
| Arabic, right to left, both fonts | Expo Go resets the direction, so this needs our own development build | no fallback: stop |
| Login against the API | first real request from the phone | fix the setup |
| Another person's pick in a party shows live | Microsoft does not list React Native for the SignalR JavaScript client | load the party again every 3 seconds while its screen is open (within the 300 a minute of D-72) |
| `youtube.ts`, `photoSize.ts` give the same results as on the web | they use `URL`, which React Native has supported only in part | `react-native-url-polyfill` |
| Photos from Flickr, Wikimedia and TheMealDB load | Wikimedia already answered `429` under load, and an app identifies itself differently from a browser | send an app name with photo requests; then the first letter, as on the web |

**Results, 2026-12-22** (Galaxy S22 Ultra, Android 16, phone language English, debug build):
- Passed: right to left and both fonts; login; a guest's join, pick and removal showed on the phone without a touch; `youtubeId`, `cardPhoto`, `URLSearchParams` and `atob` answer as on the web; secure storage; photos from Flickr, TheMealDB and `upload.wikimedia.org`. No URL package is needed, and plain `http` works in the debug build without `expo-build-properties`.
- **Failed: `thumb.wikimedia.org`.** The phone could not open a connection to it, and the computer only sometimes. The same file under the same path on `upload.wikimedia.org` loaded on the phone. Solved the same day (D-105): such links are asked for from `upload.wikimedia.org`, and both sizes load on the phone.
- Wikimedia answers `403` to a request that only names a library (`okhttp/…`). Without a name of our own, the photo request carries the phone's model. So photos are asked for as `Aklena/{version}`.
- A party after a lost connection (Task 6.11, on the emulator): with the API stopped for a minute the room stays on the screen, and changes show again by themselves after it is back. SignalR's own reconnect gives up after about 40 seconds, so the app opens new connections itself.

## 9. Order of work
1. The checks of §8.
2. Base: navigation, look, API client, session, login and register.
3. Dishes: list, filters, dish page, preparation methods, fridge.
4. Taste: tray, "اختارلي", like and dislike, cart, shopping list, undo, history, settings.
5. Party: start, join, room, choosing dishes, decide, live updates.
6. Party links open the app; share sheet.
7. Release APK, tried on a second phone by someone at home.

Steps 1 to 5 can run against the API on this computer, through the cable. Steps 6 and 7 need the addresses of Phase 5.

Each step becomes tasks in `02-checklist.md` after approval.

**Tests:** unit tests (`jest-expo`) for the code without screens: the API client, session, party code from a link, countdown, and the copied helpers. Screens are checked by hand on a phone against a written list, at a small and a large font size. The API tests stay as they are.

**Done when:** a home member installs the APK, logs in, eats a dish from the cart, and finishes a party with a guest who is in a browser; the meal is in the history of every registered participant.

## 10. Answered by Nour
**Q1. Where is the APK built? Decided by Nour, 2026-12-22: on this computer**, with Android Studio and a separate JDK 17, the version Expo asks for (`npx expo run:android`). No account, no monthly limit, and the code and the keystore stay here. The cost: several GB, and slower builds. The alternative was Expo's servers (15 Android builds a month free, needs an account).

**Q2. Logging in every 7 days. Decided by Nour, 2026-12-22: renew while in use**
- **Renew while in use (chosen):** a new endpoint gives a fresh 7-day token to a user whose token is still valid, so someone who opens the app every week stays in. Changing the password or "log out of all devices" still stops it (D-75). The cost: a stolen token can also be renewed until then. Admin tokens are not renewed.
- **Leave it (not chosen):** everyone logs in again each week.
- Either way, an admin account is logged out after 2 hours, so Nour should use a normal account in the app.

## 11. Left to the builder
File layout inside `mobile/`, how state is kept, exact animations, and sizes, as long as §5 and §7 hold.

## 12. Check again at release
- Android's developer verification: it has started in four countries (Egypt is not one) and goes global in 2027. A free account for up to 20 devices exists for hobbyists.

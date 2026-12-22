# Aklena for Android

React Native with Expo (SDK 58) and TypeScript. The design is in `docs/06-mobile-app.md`.

## Needed once
- Node 22.13 or newer, JDK 17 (`JAVA_HOME`), Android SDK 37.0 (`ANDROID_HOME`).
- On Windows: CMake **3.31.6** (Android Studio → SDK Manager → SDK Tools → Show Package Details) and long paths turned on in Windows. The default CMake stops at file paths longer than 260 characters.
- A phone with USB debugging on.

## Run
```
npm install
adb reverse tcp:5095 tcp:5095
npx expo run:android --device
```
The API must be running on `http://localhost:5095`. `adb reverse` lets the phone reach it through the cable; do it again after the cable is unplugged.

"SDK location not found" means this terminal does not have `ANDROID_HOME`: open a new one after setting it. An emulator needs a build for its own processor: `gradlew app:assembleDebug -PreactNativeArchitectures=x86_64` in `android/`.

## Addresses
`EXPO_PUBLIC_API_URL` and `EXPO_PUBLIC_WEB_URL` are put into the app when it is built. Without them a development build uses this computer (`localhost:5095` and `localhost:5173`). A release build needs both, with `https`, or it does not start. Anyone can read them in the APK: no secrets there.

## Native project
`android/` is generated: change `app.config.ts`, then `npx expo prebuild -p android --clean`.

## Shared code
Files in `src/shared/` are copies from `client/src`; the first line of each names its original. Change both.

## Check
```
npm test
npm run typecheck
npm run lint
```

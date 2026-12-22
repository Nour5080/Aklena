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

`android/` is generated: change `app.config.ts`, then `npx expo prebuild -p android --clean`.

## Shared code
Files in `src/shared/` are copies from `client/src`; the first line of each names its original. Change both.

## Check
```
npm test
npm run typecheck
npm run lint
```

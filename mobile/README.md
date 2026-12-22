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

`android/` is generated: change `app.config.ts`, then `npx expo prebuild -p android --clean`.

## Check
```
npm run typecheck
npm run lint
```

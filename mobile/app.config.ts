import { withGradleProperties, type ConfigPlugin } from 'expo/config-plugins'
import type { ExpoConfig } from 'expo/config'

const plex = 'node_modules/@expo-google-fonts/ibm-plex-sans-arabic'

/**
 * Some C++ files get a path longer than 260 characters, and the default CMake (3.22) stops there on Windows.
 * This version does not. See https://docs.expo.dev/troubleshooting/windows-long-paths/
 */
const withLongPaths: ConfigPlugin = (config) =>
  process.platform !== 'win32' ? config : withGradleProperties(config, (gradle) => {
    const key = 'android.cmakeVersion'
    gradle.modResults = gradle.modResults.filter((line) => line.type !== 'property' || line.key !== key)
    gradle.modResults.push({ type: 'property', key, value: '3.31.6' })
    return gradle
  })

const config: ExpoConfig = {
  name: 'أكلنا',
  slug: 'aklena',
  version: '0.1.0',
  scheme: 'aklena',
  orientation: 'portrait',
  platforms: ['android'],
  icon: './assets/icon.png',
  android: {
    // Android knows an app by this id: with another one, an update becomes a different app.
    package: 'io.github.nour5080.aklena',
    versionCode: 1,
    // Android cuts the icon into the phone's own shape, so the plate stays in the middle two thirds.
    adaptiveIcon: { foregroundImage: './assets/icon-front.png', backgroundColor: '#1d4e9e' },
    // Expo's template and expo-image ask for these; the app uses none of them.
    blockedPermissions: [
      'android.permission.SYSTEM_ALERT_WINDOW',
      'android.permission.READ_EXTERNAL_STORAGE',
      'android.permission.WRITE_EXTERNAL_STORAGE',
    ],
  },
  plugins: [
    ['expo-router', { sitemap: false }], // a list of all screens, made for the developer
    'expo-status-bar',
    'expo-secure-store',
    'expo-image',
    // Right to left, whatever the phone's language.
    ['expo-localization', { supportsRTL: true, forcesRTL: true }],
    // The fonts are part of the APK, so no screen waits for them. `fontFamily` + `fontWeight` picks the file.
    ['expo-font', {
      android: {
        fonts: [
          {
            fontFamily: 'Lalezar',
            fontDefinitions: [
              { path: 'node_modules/@expo-google-fonts/lalezar/400Regular/Lalezar_400Regular.ttf', weight: 400 },
            ],
          },
          {
            fontFamily: 'IBMPlexSansArabic',
            fontDefinitions: [
              { path: `${plex}/400Regular/IBMPlexSansArabic_400Regular.ttf`, weight: 400 },
              { path: `${plex}/600SemiBold/IBMPlexSansArabic_600SemiBold.ttf`, weight: 600 },
              { path: `${plex}/700Bold/IBMPlexSansArabic_700Bold.ttf`, weight: 700 },
            ],
          },
        ],
      },
    }],
  ],
  experiments: { typedRoutes: true },
}

export default withLongPaths(config)

// Expo puts EXPO_PUBLIC_ values into the app when it is built. Anyone can read them, so nothing secret goes here.

/** Everything the app sends, passwords too, goes to this address, so a release build takes https only. */
export function addressOf(name: string, value: string | undefined, local: string, isDevelopment: boolean): string {
  if (!value && isDevelopment) return local
  const pattern = isDevelopment ? /^https?:\/\/[^/]/ : /^https:\/\/[^/]/
  if (!value || !pattern.test(value)) throw new Error(`${name} must be an https address. It is "${value ?? ''}".`)
  return value.replace(/\/+$/, '')
}

// On the phone, "localhost" is the computer: `adb reverse tcp:5095 tcp:5095`.
export const apiUrl = addressOf('EXPO_PUBLIC_API_URL', process.env.EXPO_PUBLIC_API_URL, 'http://localhost:5095', __DEV__)
export const webUrl = addressOf('EXPO_PUBLIC_WEB_URL', process.env.EXPO_PUBLIC_WEB_URL, 'http://localhost:5173', __DEV__)

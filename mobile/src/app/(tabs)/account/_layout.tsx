import { Stack } from 'expo-router'

/** Lies under the other screens of this tab when a link from elsewhere opens one of them (`withAnchor`). */
// oxlint-disable-next-line react/only-export-components -- expo-router reads it from this file
export const unstable_settings = { anchor: 'index' }

export default function AccountLayout() {
  return <Stack screenOptions={{ headerShown: false }} />
}

import type { Href, useRouter } from 'expo-router'

/** After a login: back to the screen that asked for it, or home when the app was opened on the login itself. */
export function leaveLogin(router: ReturnType<typeof useRouter>) {
  if (router.canGoBack()) router.back()
  else router.replace('/' as Href) // the generated types only know it as /index
}

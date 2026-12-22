import { useFocusEffect } from 'expo-router'
import { useCallback, useEffect, useRef } from 'react'
import { AppState } from 'react-native'

/**
 * Calls `action` each time the person comes to this screen, but not when it was just made for them: then it is
 * loading already. A screen can also be made behind another one, for example the cart after a login on the home
 * screen, and what it loaded then is old by the first time it is seen. It is also called when the app comes back to
 * the front with this screen on it: things may have changed meanwhile. `action` must stay the same function.
 */
export function useOnReturn(action: () => void) {
  const isNew = useRef(true)
  useFocusEffect(useCallback(() => {
    if (!isNew.current) action()
    const listening = AppState.addEventListener('change', (state) => {
      if (state === 'active') action()
    })
    return () => listening.remove()
  }, [action]))
  // After the one above, so a screen that is made in front of the person is still new there.
  useEffect(() => { isNew.current = false }, [])
}

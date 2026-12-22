import { useFocusEffect } from 'expo-router'
import { useCallback, useRef } from 'react'

/** Calls `action` each time the person comes back to this screen, not when it opens. `action` must stay the same function. */
export function useOnReturn(action: () => void) {
  const opened = useRef(false)
  useFocusEffect(useCallback(() => {
    if (opened.current) action()
    opened.current = true
  }, [action]))
}

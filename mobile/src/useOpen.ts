import { useNavigation, useRouter, type Href } from 'expo-router'
import { useCallback } from 'react'

// A screen that was just opened is not in front yet when the second of two quick taps comes, so for a moment
// nothing else opens, from any button. performance.now: it does not follow the phone's clock when that is changed.
const pause = 500
let lastOpened = -pause

/**
 * Opens a screen above this one, only while this one is in front: two quick taps would open it twice, and an answer
 * that arrives after the person went to another screen must not pull them back.
 */
export function useOpen(): (href: Href) => void {
  const router = useRouter()
  const navigation = useNavigation()
  return useCallback((href: Href) => {
    if (!navigation.isFocused() || performance.now() - lastOpened < pause) return
    lastOpened = performance.now()
    router.push(href)
  }, [router, navigation])
}

import { useEffect, useState } from 'react'
import { AccessibilityInfo } from 'react-native'

/** True when the person turned on "remove animations" in Android. It follows the setting while the app is open. */
export function useStill(): boolean {
  const [still, setStill] = useState(false)
  useEffect(() => {
    void AccessibilityInfo.isReduceMotionEnabled().then(setStill)
    const listening = AccessibilityInfo.addEventListener('reduceMotionChanged', setStill)
    return () => listening.remove()
  }, [])
  return still
}

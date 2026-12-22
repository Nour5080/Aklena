import { useEffect, useState } from 'react'
import { AppState, StyleSheet, Text, View } from 'react-native'
import { secondsLeft } from '@/cart/undo'
import { colors, type } from '@/theme'
import { Button } from './Button'

type Props = { dishName: string; deadline: number; busy: boolean; onUndo: () => void; onExpire: () => void }

/** A bar under the screen with a countdown. `onExpire` is called when the time is up. */
export function UndoBar({ dishName, deadline, busy, onUndo, onExpire }: Props) {
  const [now, setNow] = useState(Date.now)
  const left = secondsLeft(deadline, now)

  // Android stops timers while the app is in the background, so coming back sets the number at once too.
  useEffect(() => {
    const tick = () => setNow(Date.now())
    const timer = setInterval(tick, 1000)
    const listening = AppState.addEventListener('change', tick)
    return () => {
      clearInterval(timer)
      listening.remove()
    }
  }, [])

  useEffect(() => {
    if (left === 0) onExpire()
  }, [left, onExpire])

  return (
    <View style={styles.bar}>
      {/* Only this text is read out when the bar appears, not the number every second. */}
      <Text accessibilityLiveRegion="polite" style={styles.text}>سجّلنا إنكم هتاكلوا {dishName}، وفضّينا السلة.</Text>
      <Button icon="undo" label={`تراجع (${left})`} disabled={busy || left === 0} onPress={onUndo} />
    </View>
  )
}

const styles = StyleSheet.create({
  bar: { gap: 12, margin: 12, paddingHorizontal: 18, paddingVertical: 16, backgroundColor: colors.ink, borderRadius: 14 },
  text: { ...type.body, color: '#ffffff' },
})

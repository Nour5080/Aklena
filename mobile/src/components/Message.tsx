import type { ReactNode } from 'react'
import { StyleSheet, Text, View } from 'react-native'
import { colors, type } from '@/theme'
import { Button } from './Button'

export function Loading() {
  return <Text style={styles.loading} accessibilityLiveRegion="polite">بنحضّر…</Text>
}

/** Screen readers read it as soon as it appears. */
export function ErrorMessage({ children, onRetry }: { children: ReactNode; onRetry?: () => void }) {
  return (
    <View style={[styles.box, styles.error]} accessibilityRole="alert" accessibilityLiveRegion="assertive">
      <Text style={[type.strong, { color: colors.tomatoDark }]}>{children}</Text>
      {onRetry && <Button label="جرّب تاني" onPress={onRetry} />}
    </View>
  )
}

export function OkMessage({ children }: { children: ReactNode }) {
  return (
    <View style={[styles.box, styles.ok]} accessibilityLiveRegion="polite">
      <Text style={type.strong}>{children}</Text>
    </View>
  )
}

const styles = StyleSheet.create({
  loading: { ...type.body, color: colors.inkSoft, textAlign: 'center', padding: 32 },
  box: { gap: 12, paddingHorizontal: 16, paddingVertical: 12, borderRadius: 8, borderStartWidth: 6 },
  error: { backgroundColor: colors.tomatoPale, borderColor: colors.tomato },
  ok: { backgroundColor: colors.sky, borderColor: colors.rim },
})

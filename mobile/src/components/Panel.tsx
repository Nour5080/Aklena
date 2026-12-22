import type { ReactNode } from 'react'
import { StyleSheet, View } from 'react-native'
import { colors } from '@/theme'

/** The white card with the blue edge. */
export function Panel({ children }: { children: ReactNode }) {
  return <View style={styles.panel}>{children}</View>
}

const styles = StyleSheet.create({
  panel: {
    gap: 18, paddingHorizontal: 22, paddingVertical: 24,
    backgroundColor: colors.enamel, borderTopWidth: 6, borderColor: colors.rim, borderRadius: 16,
  },
})

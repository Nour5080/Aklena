import { Image } from 'expo-image'
import type { ReactNode } from 'react'
import { StyleSheet, Text, View } from 'react-native'
import { colors, type } from '@/theme'

/** An empty plate, what is empty, and what to do next. */
export function EmptyState({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <View style={styles.panel}>
      <Image source={require('../../assets/plate.webp')} style={styles.plate} />
      <Text accessibilityRole="header" style={styles.title}>{title}</Text>
      {children}
    </View>
  )
}

const styles = StyleSheet.create({
  panel: {
    alignItems: 'center', gap: 18, paddingHorizontal: 22, paddingVertical: 24,
    backgroundColor: colors.enamel, borderTopWidth: 6, borderColor: colors.rim, borderRadius: 16,
  },
  plate: { width: 170, height: 170, borderRadius: 85, boxShadow: '5px 9px 12px rgba(8, 20, 46, 0.3)' },
  title: { ...type.h2, textAlign: 'center' },
})

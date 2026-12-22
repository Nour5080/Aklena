import { Image } from 'expo-image'
import type { ReactNode } from 'react'
import { StyleSheet, Text } from 'react-native'
import { type } from '@/theme'
import { Panel } from './Panel'

/** An empty plate, what is empty, and what to do next. */
export function EmptyState({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <Panel>
      <Image source={require('../../assets/plate.webp')} style={styles.plate} />
      <Text accessibilityRole="header" style={styles.title}>{title}</Text>
      {children}
    </Panel>
  )
}

const styles = StyleSheet.create({
  plate: { alignSelf: 'center', width: 170, height: 170, borderRadius: 85, boxShadow: '5px 9px 12px rgba(8, 20, 46, 0.3)' },
  title: { ...type.h2, textAlign: 'center' },
})

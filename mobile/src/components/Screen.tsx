import { Image } from 'expo-image'
import type { ReactNode } from 'react'
import { ScrollView, StyleSheet, View } from 'react-native'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { colors } from '@/theme'

/** What the screen lies on, as on the web: a cotton sheet, a checked tablecloth, or nothing. */
const cloths = {
  cotton: { color: colors.paper, picture: require('../../assets/cotton-tall.webp') },
  gingham: { color: colors.gingham, picture: require('../../assets/gingham-tall.webp') },
  plain: { color: colors.paper, picture: null },
}

/** A screen that scrolls, below the phone's status bar. */
export function Screen({ cloth = 'plain', children }: { cloth?: keyof typeof cloths; children: ReactNode }) {
  const insets = useSafeAreaInsets()
  const { color, picture } = cloths[cloth]
  return (
    <View style={[styles.screen, { backgroundColor: color }]}>
      {picture && <Image source={picture} style={StyleSheet.absoluteFill} contentFit="cover" contentPosition="top" />}
      {/* A margin, not a padding: the text must not slide under the clock. */}
      <ScrollView keyboardShouldPersistTaps="handled" style={{ marginTop: insets.top }} contentContainerStyle={styles.content}>
        {children}
      </ScrollView>
    </View>
  )
}

const styles = StyleSheet.create({
  screen: { flex: 1 },
  content: { flexGrow: 1, gap: 18, paddingHorizontal: 20, paddingTop: 16, paddingBottom: 32 },
})

import { useCanGoBack, useRouter } from 'expo-router'
import type { ReactNode } from 'react'
import { Pressable, ScrollView, StyleSheet } from 'react-native'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { colors, touch } from '@/theme'
import { Cloth, type ClothName } from './Cloth'
import { Icon } from './Icon'

type Props = { cloth?: ClothName; back?: boolean; footer?: ReactNode; children: ReactNode }

/**
 * A screen that scrolls, below the phone's status bar. `back` adds a back arrow, for a screen above another one.
 * `footer` stays in view under the part that scrolls.
 */
export function Screen({ cloth = 'plain', back = false, footer, children }: Props) {
  const router = useRouter()
  const canGoBack = useCanGoBack()
  const insets = useSafeAreaInsets()
  return (
    <Cloth cloth={cloth}>
      {/* A margin, not a padding: the text must not slide under the clock. */}
      <ScrollView keyboardShouldPersistTaps="handled" style={{ marginTop: insets.top }} contentContainerStyle={styles.content}>
        {back && canGoBack && (
          <Pressable accessibilityRole="button" accessibilityLabel="ارجع" onPress={() => router.back()} style={styles.back}>
            <Icon name="right" size={28} color={cloth === 'cobalt' ? '#ffffff' : colors.rim} />
          </Pressable>
        )}
        {children}
      </ScrollView>
      {footer}
    </Cloth>
  )
}

const styles = StyleSheet.create({
  back: { width: touch, height: touch, marginStart: -12, marginBottom: -12, alignItems: 'center', justifyContent: 'center' },
  content: { flexGrow: 1, gap: 18, paddingHorizontal: 20, paddingTop: 16, paddingBottom: 32 },
})

import { Image } from 'expo-image'
import { useCanGoBack, useRouter } from 'expo-router'
import type { ReactNode } from 'react'
import { KeyboardAvoidingView, Pressable, ScrollView, StyleSheet, View } from 'react-native'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { colors, touch } from '@/theme'
import { Icon } from './Icon'

/** What the screen lies on, as on the web: a cotton sheet, a checked tablecloth, or nothing. */
const cloths = {
  cotton: { color: colors.paper, picture: require('../../assets/cotton-tall.webp') },
  gingham: { color: colors.gingham, picture: require('../../assets/gingham-tall.webp') },
  plain: { color: colors.paper, picture: null },
}

/** A screen that scrolls, below the phone's status bar. `back` adds a back arrow, for a screen above another one. */
export function Screen({ cloth = 'plain', back = false, children }: { cloth?: keyof typeof cloths; back?: boolean; children: ReactNode }) {
  const router = useRouter()
  const canGoBack = useCanGoBack()
  const insets = useSafeAreaInsets()
  const { color, picture } = cloths[cloth]
  return (
    <View style={[styles.screen, { backgroundColor: color }]}>
      {picture && <Image source={picture} style={StyleSheet.absoluteFill} contentFit="cover" contentPosition="top" />}
      {/* Android draws the keyboard over the app, so the screen makes room for it. */}
      <KeyboardAvoidingView behavior="padding" style={styles.screen}>
        {/* A margin, not a padding: the text must not slide under the clock. */}
        <ScrollView keyboardShouldPersistTaps="handled" style={{ marginTop: insets.top }} contentContainerStyle={styles.content}>
          {back && canGoBack && (
            <Pressable accessibilityRole="button" accessibilityLabel="ارجع" onPress={() => router.back()} style={styles.back}>
              <Icon name="right" size={28} color={colors.rim} />
            </Pressable>
          )}
          {children}
        </ScrollView>
      </KeyboardAvoidingView>
    </View>
  )
}

const styles = StyleSheet.create({
  screen: { flex: 1 },
  back: { width: touch, height: touch, marginStart: -12, marginBottom: -12, alignItems: 'center', justifyContent: 'center' },
  content: { flexGrow: 1, gap: 18, paddingHorizontal: 20, paddingTop: 16, paddingBottom: 32 },
})

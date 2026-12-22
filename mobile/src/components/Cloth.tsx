import { Image } from 'expo-image'
import { useIsFocused } from 'expo-router'
import { StatusBar } from 'expo-status-bar'
import type { ReactNode } from 'react'
import { KeyboardAvoidingView, StyleSheet, View } from 'react-native'
import { colors } from '@/theme'

/** What a screen lies on, as on the web: a cotton sheet, a checked tablecloth, blue linen, or nothing. */
const cloths = {
  cotton: { color: colors.paper, picture: require('../../assets/cotton-tall.webp') },
  gingham: { color: colors.gingham, picture: require('../../assets/gingham-tall.webp') },
  cobalt: { color: colors.rim, picture: require('../../assets/cobalt-tall.webp') },
  plain: { color: colors.paper, picture: null },
}

export type ClothName = keyof typeof cloths

/** The ground of every screen. What is inside does the scrolling. */
export function Cloth({ cloth, children }: { cloth: ClothName; children: ReactNode }) {
  const { color, picture } = cloths[cloth]
  const inFront = useIsFocused()
  return (
    <View style={[styles.fill, { backgroundColor: color }]}>
      {/* The phone's clock is white on the blue cloth. Only in front: this screen stays alive behind the next one. */}
      {cloth === 'cobalt' && inFront && <StatusBar style="light" />}
      {picture && <Image source={picture} style={StyleSheet.absoluteFill} contentFit="cover" contentPosition="top" />}
      {/* Android draws the keyboard over the app, so the screen makes room for it. */}
      <KeyboardAvoidingView behavior="padding" style={styles.fill}>{children}</KeyboardAvoidingView>
    </View>
  )
}

const styles = StyleSheet.create({ fill: { flex: 1 } })

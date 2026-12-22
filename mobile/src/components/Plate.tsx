import Constants from 'expo-constants'
import { Image } from 'expo-image'
import { useState } from 'react'
import { StyleSheet, Text, View } from 'react-native'
import { cardPhoto, fullPhoto } from '@/shared/photoSize'
import { colors } from '@/theme'

// Without a name of our own, the request carries the phone's model, and Wikimedia refuses names of libraries (D-105).
const headers = { 'User-Agent': `Aklena/${Constants.expoConfig?.version ?? '0'}` }

/**
 * The dish photo served on an enamel plate. It fills the width of the place it is in.
 * size="card": a small plate, so a smaller copy of the photo is asked for (D-92); if it fails, the full one.
 * The first letter of the name shows when there is no photo or none of its links load.
 */
export function Plate({ url, name, size }: { url: string | null | undefined; name: string; size: 'card' | 'full' }) {
  // The links that failed to load, so the next one is tried and the same one is never asked for again.
  const [failed, setFailed] = useState<string[]>([])
  const [width, setWidth] = useState(0)
  const tries = url ? (size === 'card' ? [cardPhoto(url), fullPhoto(url)] : [fullPhoto(url)]) : []
  const src = tries.find((link) => !failed.includes(link))

  return (
    <View
      style={styles.plate} accessible={false} importantForAccessibility="no-hide-descendants"
      onLayout={(e) => setWidth(e.nativeEvent.layout.width)}
    >
      <Image source={require('../../assets/plate.webp')} style={StyleSheet.absoluteFill} />
      {src ? (
        <View style={styles.food}>
          <Image
            source={{ uri: src, headers }} style={StyleSheet.absoluteFill} contentFit="cover" recyclingKey={src}
            onError={() => setFailed((list) => [...list, src])}
          />
          {/* The plate's wall shades the food, so it lies in the plate and not on top of it. */}
          <View style={[StyleSheet.absoluteFill, styles.round, { boxShadow: shade(width) }]} />
        </View>
      ) : width > 0 && ( // Android stops at a text of size 0
        // It follows the plate, not the phone's font size: it is a picture.
        <Text allowFontScaling={false} style={[styles.letter, { fontSize: width * 0.42, lineHeight: width * 0.6 }]}>
          {name.trim().charAt(0)}
        </Text>
      )}
    </View>
  )
}

const shade = (width: number) =>
  `inset ${width * 0.022}px ${width * 0.03}px ${width * 0.045}px rgba(20, 14, 10, 0.5), inset 0px 0px ${width * 0.015}px rgba(20, 14, 10, 0.45)`

const styles = StyleSheet.create({
  plate: {
    width: '100%', aspectRatio: 1, alignItems: 'center', justifyContent: 'center',
    borderRadius: 9999, boxShadow: '3px 6px 8px rgba(8, 20, 46, 0.3)',
  },
  food: { width: '73%', aspectRatio: 1, borderRadius: 9999, overflow: 'hidden' },
  round: { borderRadius: 9999 },
  letter: { fontFamily: 'Lalezar', color: colors.rim },
})

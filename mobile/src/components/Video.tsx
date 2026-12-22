import { Pressable, StyleSheet, View } from 'react-native'
import { openLink, videoLink } from '@/openLink'
import { colors } from '@/theme'
import { Button } from './Button'
import { Icon } from './Icon'
import { Plate } from './Plate'

/** The dish on a plate with a play button. The video opens in the YouTube app or the browser. */
export function Video({ url, imageUrl, dishName }: { url: string; imageUrl: string | null; dishName: string }) {
  const link = videoLink(url)
  if (!link) return <Button label="افتح الفيديو" onPress={() => void openLink(url)} />
  return (
    <Pressable accessibilityRole="button" accessibilityLabel={`شغّل فيديو ${dishName}`} onPress={() => void openLink(link)} style={styles.cover}>
      <View style={styles.plate}><Plate url={imageUrl} name={dishName} size="card" /></View>
      <View style={styles.play}><Icon name="play" size={30} color="#ffffff" /></View>
    </Pressable>
  )
}

const styles = StyleSheet.create({
  cover: { width: '100%', aspectRatio: 16 / 9, alignItems: 'center', justifyContent: 'center', overflow: 'hidden', backgroundColor: colors.ink, borderRadius: 14 },
  plate: { width: '46%', opacity: 0.6 },
  play: {
    position: 'absolute', width: 72, height: 72, alignItems: 'center', justifyContent: 'center',
    backgroundColor: colors.tomato, borderWidth: 4, borderColor: '#ffffff', borderRadius: 36,
  },
})

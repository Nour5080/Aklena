import { useRouter } from 'expo-router'
import { useEffect } from 'react'
import { AccessibilityInfo, StyleSheet, Text, useWindowDimensions, View } from 'react-native'
import Animated from 'react-native-reanimated'
import { nameSize } from '@/fit'
import { nameOf } from '@/party/texts'
import type { Party } from '@/shared/types'
import { type } from '@/theme'
import { useOpen } from '@/useOpen'
import { useStill } from '@/useStill'
import { Button } from './Button'
import { Plate } from './Plate'

/** The whole screen says what was chosen. It lies on the blue cloth. */
export function Decided({ party }: { party: Party }) {
  const router = useRouter()
  const openScreen = useOpen()
  const still = useStill()
  const { width, height } = useWindowDimensions()
  const dish = party.decidedDish
  const isGuest = party.participants.find((p) => p.id === party.myParticipantId)?.isGuest
  const people = party.participants.map((p) => (p.id === party.myParticipantId ? 'إنت' : nameOf(p))).join('، ')
  const title = dish ? `هناكل ${dish.nameAr}` : 'اللمّة اتحسمت'

  // It can appear by itself, while the person is doing something else.
  useEffect(() => AccessibilityInfo.announceForAccessibility(title), [title])

  return (
    <>
      <Text accessibilityRole="header" style={[type.strong, styles.small]}>اللمّة اتحسمت</Text>
      {dish && (
        <>
          <Text allowFontScaling={false} style={[styles.name, { fontSize: nameSize(title, width - 40) }]}>{title}</Text>
          <Animated.View style={[styles.plate, { width: Math.min((width - 40) * 0.88, 432, height * 0.5) }, !still && styles.served]}>
            <Plate url={dish.imageUrl} name={dish.nameAr} size="full" />
          </Animated.View>
        </>
      )}
      <Text style={[type.body, styles.white]}>{people}</Text>
      <View style={styles.actions}>
        {!isGuest && <Button label="شوف أكلت إيه" onPress={() => router.dismissTo('/account/history', { withAnchor: true })} />}
        {dish && <Button kind="onBlue" label="افتح الطريقة" onPress={() => openScreen({ pathname: '/dishes/[id]', params: { id: dish.dishId } })} />}
      </View>
    </>
  )
}

const styles = StyleSheet.create({
  small: { fontSize: 20, color: '#ffffff', textAlign: 'center' },
  name: { fontFamily: 'Lalezar', color: '#ffffff', textAlign: 'center' },
  plate: { alignSelf: 'center' },
  served: {
    animationName: {
      from: { opacity: 0, transform: [{ translateY: 32 }, { rotate: '-14deg' }, { scale: 0.9 }] },
      to: { opacity: 1, transform: [{ translateY: 0 }, { rotate: '0deg' }, { scale: 1 }] },
    },
    animationDuration: 600, animationTimingFunction: 'ease-out',
  },
  white: { color: '#ffffff', textAlign: 'center' },
  actions: { gap: 12 },
})

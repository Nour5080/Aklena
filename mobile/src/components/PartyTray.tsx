import { Image } from 'expo-image'
import { useState, type ReactNode } from 'react'
import { Pressable, StyleSheet, Text, useWindowDimensions, View } from 'react-native'
import Animated from 'react-native-reanimated'
import { platesOnTray, seatsAround } from '@/party/onTray'
import type { PartyCartItem, PartyParticipant } from '@/shared/types'
import { colors, type } from '@/theme'
import { useStill } from '@/useStill'
import { Plate } from './Plate'

const biggest = 0.6 // every plate is drawn at this share of the tray and made smaller, so its size can glide

type Props = {
  /** Most wanted first. */
  dishes: PartyCartItem[]
  selected: PartyCartItem | undefined
  participants: PartyParticipant[]
  myId: string
  onSelect: (dishId: string) => void
}

/** The party at a glance: the more people want a dish, the bigger its plate; names turn red on their choice. */
export function PartyTray({ dishes, selected, participants, myId, onSelect }: Props) {
  const { width: screen, height } = useWindowDimensions()
  const still = useStill()
  const tray = Math.min(screen - 88, 384, height * 0.62)
  const plate = tray * biggest

  return (
    <View style={[styles.tray, { width: tray, height: tray }]}>
      <Image source={require('../../assets/tray.webp')} style={[StyleSheet.absoluteFill, styles.metal]} />
      {platesOnTray(dishes, selected).map(({ dish, right, down, size }) => {
        const isSelected = dish === selected
        const x = right * tray
        const y = down * tray
        const toEdge = size * tray * 0.34 // from the middle of the plate to where the number sits
        return (
          <Layer key={dish.dishId} front={isSelected}>
            <Animated.View style={[!still && styles.glide, { transform: [{ translateX: x }, { translateY: y }, { scale: size / biggest }] }]}>
              <Pressable
                accessibilityRole="button" accessibilityLabel={`${dish.nameAr}، ${dish.count} عايزينه`} accessibilityState={{ selected: isSelected }}
                onPress={() => onSelect(dish.dishId)} style={{ width: plate, height: plate }}
              >
                <Plate url={dish.imageUrl} name={dish.nameAr} size="card" />
              </Pressable>
            </Animated.View>
            {/* Beside the plate and not on it, so it keeps its own size. */}
            <Animated.View
              pointerEvents="none" importantForAccessibility="no-hide-descendants"
              style={[styles.votes, isSelected && styles.red, !still && styles.glide, { transform: [{ translateX: x + toEdge }, { translateY: y - toEdge }] }]}
            >
              <Text allowFontScaling={false} style={styles.votesText}>{dish.count}</Text>
            </Animated.View>
          </Layer>
        )
      })}
      {/* Screen readers find the same people in the list below. */}
      <View pointerEvents="none" style={[StyleSheet.absoluteFill, styles.seats]} importantForAccessibility="no-hide-descendants">
        {seatsAround(participants, myId, selected).map((seat) => (
          <Seat key={seat.key} angle={seat.angle} tray={tray} screen={screen} wants={seat.wants} isGuest={seat.isGuest} text={seat.text} />
        ))}
      </View>
    </View>
  )
}

/** As big as the tray, with its content in the middle: from there a move to the right is the same in every language. */
function Layer({ front = false, children }: { front?: boolean; children: ReactNode }) {
  return <View pointerEvents="box-none" style={[StyleSheet.absoluteFill, styles.layer, front && styles.front]}>{children}</View>
}

type SeatProps = { angle: number; tray: number; screen: number; text: string; isGuest: boolean; wants: boolean }

function Seat({ angle, tray, screen, text, isGuest, wants }: SeatProps) {
  const [width, setWidth] = useState(0)
  const room = Math.max(0, screen / 2 - width / 2 - 6) // how far from the middle it may go without leaving the screen
  const x = Math.min(room, Math.max(-room, Math.sin(angle) * tray * 0.49))
  const y = -Math.cos(angle) * tray * 0.51
  return (
    <Layer>
      <View
        onLayout={(e) => setWidth(e.nativeEvent.layout.width)}
        // Hidden until its width is known, or it would jump.
        style={[styles.seat, wants && styles.red, { opacity: width > 0 ? 1 : 0, transform: [{ translateX: x }, { translateY: y }] }]}
      >
        <Text numberOfLines={1} maxFontSizeMultiplier={1.3} style={[styles.name, wants && styles.onRed]}>{text}</Text>
        {isGuest && <Text maxFontSizeMultiplier={1.3} style={[styles.guest, wants && styles.onRed]}>ضيف</Text>}
      </View>
    </Layer>
  )
}

const styles = StyleSheet.create({
  tray: { alignSelf: 'center', marginVertical: 22 },
  metal: { borderRadius: 9999, boxShadow: '8px 14px 26px rgba(20, 35, 61, 0.45)' },
  layer: { alignItems: 'center', justifyContent: 'center' },
  front: { zIndex: 1 },
  seats: { zIndex: 2 },
  glide: { transitionProperty: 'transform', transitionDuration: 350 },
  votes: {
    position: 'absolute', width: 36, height: 36, alignItems: 'center', justifyContent: 'center',
    borderWidth: 3, borderColor: '#ffffff', borderRadius: 18, backgroundColor: colors.ink,
  },
  votesText: { fontFamily: 'Lalezar', fontSize: 19, lineHeight: 28, color: '#ffffff' },
  red: { backgroundColor: colors.tomato },
  seat: {
    flexDirection: 'row', alignItems: 'baseline', gap: 6, maxWidth: 144, paddingHorizontal: 16, paddingVertical: 5,
    borderRadius: 99, backgroundColor: colors.enamel, boxShadow: '0px 4px 10px rgba(20, 35, 61, 0.22)',
  },
  // A long name is cut; "guest" beside it never is.
  name: { ...type.strong, flexShrink: 1 },
  guest: { ...type.body, fontSize: 13 },
  onRed: { color: '#ffffff' },
})

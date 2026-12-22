import { Image } from 'expo-image'
import { useMemo, type ReactNode } from 'react'
import { PanResponder, Pressable, StyleSheet, Text, View } from 'react-native'
import Animated, { useAnimatedStyle, type SharedValue } from 'react-native-reanimated'
import { shortWay, swipeTo, wrap } from '@/dishes/wheel'
import type { DishSummary } from '@/shared/types'
import { colors } from '@/theme'
import { Icon } from './Icon'
import { Plate } from './Plate'

const small = 0.54 // a plate that is not at the top

type Props = {
  dishes: DishSummary[]
  /** Where the tray stands or is going: `dishes[turn]` is at the top. */
  turn: number
  position: SharedValue<number>
  /** The size of the plate at the top; everything else is a share of it. */
  plate: number
  busy: boolean
  /** Turn there. The same turn again: go back to it, after a swipe that was too short. */
  onTurn: (turn: number) => void
  onOpen: (dish: DishSummary) => void
  onPick: () => void
  /** Lies around the plate at the top. */
  children?: ReactNode
}

/** A round tray that turns: the dish at the top is the one on the screen. */
export function Wheel({ dishes, turn, position, plate, busy, onTurn, onOpen, onPick, children }: Props) {
  const size = dishes.length
  const orbit = plate * 0.755 // from the middle of the tray to the middle of a plate
  const middle = plate * 1.275 // from the top of this view to the middle of the tray
  const tray = plate * 2.126
  const hub = plate * 0.34
  const stepWidth = (orbit * 2 * Math.PI) / size

  const swipe = useMemo(() => {
    let from = 0
    return PanResponder.create({
      // Only a move to the side is ours: a tap stays with the plates, up and down stays with the page.
      onMoveShouldSetPanResponder: (_, g) => !busy && size > 1 && Math.abs(g.dx) > 8 && Math.abs(g.dx) > Math.abs(g.dy) * 1.5,
      onPanResponderGrant: () => { from = position.get() },
      onPanResponderMove: (_, g) => position.set(from + g.dx / stepWidth),
      onPanResponderRelease: (_, g) => onTurn(swipeTo(from, g.dx, g.vx, stepWidth)),
      onPanResponderTerminate: () => onTurn(turn),
    })
  }, [busy, size, stepWidth, turn, position, onTurn])

  return (
    <View style={[styles.wheel, { height: plate * 1.5 }]} {...swipe.panHandlers}>
      <View style={[styles.layer, { top: middle - tray / 2 }]} pointerEvents="none">
        <Image source={require('../../assets/tray.webp')} style={{ width: tray, height: tray }} />
      </View>
      {dishes.map((dish, index) => {
        const isCurrent = index === wrap(turn, size)
        return (
          <OnTray key={index} index={index} size={size} position={position} orbit={orbit} top={middle - plate / 2} front={isCurrent}>
            <Pressable
              accessibilityRole="button" accessibilityLabel={isCurrent ? `افتح ${dish.nameAr}` : dish.nameAr} disabled={busy}
              onPress={() => (isCurrent ? onOpen(dish) : onTurn(shortWay(turn, index, size)))}
              style={{ width: plate, height: plate }}
            >
              <Plate url={dish.imageUrl} name={dish.nameAr} size="full" />
            </Pressable>
          </OnTray>
        )
      })}
      <View pointerEvents="none" style={[styles.layer, { top: middle - orbit - plate / 2, height: plate, zIndex: 2 }]}>{children}</View>
      <View pointerEvents="box-none" style={[styles.layer, styles.hub, { top: middle - hub / 2 }]}>
        {size > 1 && <Arrow icon="right" label="الطبق اللي قبله" disabled={busy} onPress={() => onTurn(turn - 1)} />}
        <Pressable
          accessibilityRole="button" accessibilityLabel="اختارلي" accessibilityState={{ busy, disabled: busy }} disabled={busy} onPress={onPick}
          style={({ pressed }) => [styles.pick, { width: hub, height: hub }, pressed && styles.pressed]}
        >
          {/* It has to fit in the circle, so it does not grow with the phone's font. */}
          <Text allowFontScaling={false} style={[styles.pickText, { fontSize: hub * 0.25 }]}>{busy ? 'ثانية' : 'اختارلي'}</Text>
        </Pressable>
        {size > 1 && <Arrow icon="left" label="الطبق اللي بعده" disabled={busy} onPress={() => onTurn(turn + 1)} />}
      </View>
    </View>
  )
}

type OnTrayProps = { index: number; size: number; position: SharedValue<number>; orbit: number; top: number; front: boolean; children: ReactNode }

/** One place on the tray. The food stays upright while the tray turns, and the plate at the top is the big one. */
function OnTray({ index, size, position, orbit, top, front, children }: OnTrayProps) {
  const place = useAnimatedStyle(() => {
    const steps = position.get() - index
    const angle = (steps * 2 * Math.PI) / size
    const away = Math.abs(steps - Math.round(steps / size) * size) // steps between this plate and the top
    return {
      transform: [
        { translateX: Math.sin(angle) * orbit },
        { translateY: -Math.cos(angle) * orbit },
        { scale: 1 - (1 - small) * Math.min(1, away) },
      ],
    }
  })
  return <Animated.View pointerEvents="box-none" style={[styles.layer, { top, zIndex: front ? 1 : 0 }, place]}>{children}</Animated.View>
}

function Arrow({ icon, label, disabled, onPress }: { icon: 'left' | 'right'; label: string; disabled: boolean; onPress: () => void }) {
  return (
    <Pressable
      accessibilityRole="button" accessibilityLabel={label} accessibilityState={{ disabled }} disabled={disabled} onPress={onPress}
      style={({ pressed }) => [styles.arrow, pressed && styles.arrowPressed]}
    >
      <Icon name={icon} size={24} color="#ffffff" />
    </Pressable>
  )
}

const styles = StyleSheet.create({
  // The tray is wider than the screen: cut it at the edges.
  wheel: { alignSelf: 'stretch', overflow: 'hidden' },
  // As wide as the wheel with its content in the middle: the same place from the right and from the left.
  layer: { position: 'absolute', left: 0, right: 0, alignItems: 'center' },
  hub: { flexDirection: 'row', justifyContent: 'center', gap: 20, zIndex: 3 },
  pick: {
    alignItems: 'center', justifyContent: 'center', backgroundColor: colors.tomato,
    borderWidth: 6, borderColor: '#ffffff', borderRadius: 9999, boxShadow: '5px 9px 18px rgba(4, 12, 32, 0.5)',
  },
  pressed: { backgroundColor: colors.tomatoDark },
  pickText: { fontFamily: 'Lalezar', color: '#ffffff' },
  arrow: { width: 48, height: 48, alignItems: 'center', justifyContent: 'center', borderWidth: 2, borderColor: 'rgba(255, 255, 255, 0.75)', borderRadius: 24 },
  arrowPressed: { backgroundColor: 'rgba(255, 255, 255, 0.16)' },
})

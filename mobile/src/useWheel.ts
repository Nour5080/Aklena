import { Easing, ReduceMotion, useSharedValue, withTiming } from 'react-native-reanimated'
import { useStill } from './useStill'

const stepMs = 550
export const spinMs = 1600

/**
 * Where the tray is now, in steps. The number lives on the animation thread, so the plates move without drawing the
 * screen again. `turnTo` with "remove animations" on jumps there.
 */
export function useWheel() {
  const position = useSharedValue(0)
  const still = useStill()
  return {
    position,
    still,
    turnTo(turn: number, ms = stepMs) {
      position.set(still ? turn : withTiming(turn, {
        duration: ms,
        easing: ms === spinMs ? Easing.bezier(0.3, 0.05, 0.15, 1) : Easing.out(Easing.cubic),
        reduceMotion: ReduceMotion.Never, // `still` decides: Reanimated reads the setting only when the app starts
      }))
    },
  }
}

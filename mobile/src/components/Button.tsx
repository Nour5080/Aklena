import { Pressable, StyleSheet, Text } from 'react-native'
import { colors, touch, type } from '@/theme'
import { Icon, type IconName } from './Icon'

/** `hot` is the one step that matters most on a screen. `onBlue` lies on the blue cloth. */
const kinds = {
  plain: { back: colors.enamel, pressed: colors.sky, border: colors.rim, text: colors.rim },
  primary: { back: colors.rim, pressed: colors.rimDark, border: colors.rim, text: '#ffffff' },
  hot: { back: colors.tomato, pressed: colors.tomatoDark, border: colors.tomato, text: '#ffffff' },
  danger: { back: colors.enamel, pressed: colors.tomatoPale, border: colors.tomato, text: colors.tomatoDark },
  quiet: { back: colors.paper, pressed: colors.sky, border: colors.paper, text: colors.rim },
  onBlue: { back: 'transparent', pressed: 'rgba(255, 255, 255, 0.16)', border: '#ffffff', text: '#ffffff' },
}

/** `selected` is for a button that stays on, like "بحبه": screen readers say so. `spoken`: what they say instead of the label. */
type Props = { label: string; onPress: () => void; kind?: keyof typeof kinds; icon?: IconName; disabled?: boolean; selected?: boolean; spoken?: string }

export function Button({ label, onPress, kind = 'plain', icon, disabled = false, selected, spoken }: Props) {
  const look = kinds[kind]
  return (
    <Pressable
      accessibilityRole="button" accessibilityLabel={spoken} accessibilityState={{ disabled, selected }} disabled={disabled} onPress={onPress}
      style={({ pressed }) => [
        styles.button,
        { backgroundColor: pressed ? look.pressed : look.back, borderColor: look.border },
        disabled && styles.disabled,
      ]}
    >
      {icon && <Icon name={icon} color={look.text} />}
      <Text style={[kind === 'hot' ? styles.hot : styles.text, { color: look.text }]}>{label}</Text>
    </Pressable>
  )
}

const styles = StyleSheet.create({
  button: {
    minHeight: touch, paddingHorizontal: 20, paddingVertical: 8, borderWidth: 2, borderRadius: 8,
    flexDirection: 'row', alignItems: 'center', justifyContent: 'center', gap: 8,
  },
  disabled: { opacity: 0.55 },
  text: { ...type.strong, flexShrink: 1, textAlign: 'center' },
  hot: { ...type.h3, flexShrink: 1, textAlign: 'center' },
})

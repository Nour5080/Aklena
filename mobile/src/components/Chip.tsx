import { Pressable, StyleSheet, Text, View } from 'react-native'
import { colors, touch, type } from '@/theme'

const kinds = {
  have: { back: colors.rim, border: colors.rim, text: '#ffffff' },
  outline: { back: colors.enamel, border: colors.rim, text: colors.rim },
  missing: { back: colors.enamel, border: colors.tomato, text: colors.tomatoDark },
  plain: { back: 'transparent', border: 'transparent', text: colors.inkSoft },
}

/** A short fact, like an ingredient. */
export function Chip({ label, kind = 'outline' }: { label: string; kind?: keyof typeof kinds }) {
  const look = kinds[kind]
  return (
    <View style={[styles.chip, { backgroundColor: look.back, borderColor: look.border }, kind === 'missing' && styles.dashed]}>
      <Text style={[styles.text, { color: look.text }]}>{label}</Text>
    </View>
  )
}

/** One choice of a few, like a filter. */
export function ChoiceChip({ label, selected, onPress }: { label: string; selected: boolean; onPress: () => void }) {
  const look = selected ? kinds.have : kinds.outline
  return (
    <Pressable
      accessibilityRole="button" accessibilityState={{ selected }} onPress={onPress}
      style={[styles.chip, styles.choice, { backgroundColor: look.back, borderColor: look.border }]}
    >
      <Text style={[styles.text, { color: look.text }]}>{label}</Text>
    </Pressable>
  )
}

const styles = StyleSheet.create({
  chip: { minHeight: 36, justifyContent: 'center', paddingHorizontal: 14, paddingVertical: 2, borderWidth: 2, borderRadius: 99 },
  choice: { minHeight: touch },
  dashed: { borderStyle: 'dashed' },
  text: { ...type.strong, fontSize: 15 },
})

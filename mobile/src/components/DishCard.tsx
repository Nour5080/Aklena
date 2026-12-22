import { Pressable, StyleSheet, Text } from 'react-native'
import { minutesLabel } from '@/shared/labels'
import type { DishSummary } from '@/shared/types'
import { colors, type } from '@/theme'
import { Plate } from './Plate'

/** A dish in the list. The lines about the fridge only come with the fridge filter. */
export function DishCard({ dish, onPress }: { dish: DishSummary; onPress: () => void }) {
  const missing = dish.missing ?? []
  const more = (dish.missingCount ?? 0) - missing.length
  return (
    <Pressable accessibilityRole="button" onPress={onPress} style={({ pressed }) => [styles.card, pressed && styles.pressed]}>
      <Plate url={dish.imageUrl} name={dish.nameAr} size="card" />
      <Text style={styles.name}>{dish.nameAr}</Text>
      <Text style={styles.facts}>
        {dish.cuisineNameAr}{dish.prepMinutes ? `، ${minutesLabel(dish.prepMinutes)}` : ''}
      </Text>
      {typeof dish.matchPercent === 'number' && (
        <Text style={styles.match}>
          {dish.missingCount === 0 ? 'عندك كل المكونات ✓' : `عندك ${dish.matchPercent}٪ من المكونات`}
        </Text>
      )}
      {missing.length > 0 && (
        <Text style={styles.missing}>
          ناقصك: {missing.map((i) => i.name).join('، ')}{more > 0 && ` و${more} كمان`}
        </Text>
      )}
    </Pressable>
  )
}

const styles = StyleSheet.create({
  card: { flexGrow: 1, alignItems: 'center', gap: 2, paddingHorizontal: 10, paddingTop: 14, paddingBottom: 16, backgroundColor: colors.enamel, borderRadius: 14 },
  pressed: { backgroundColor: colors.sky },
  name: { ...type.h3, marginTop: 8, textAlign: 'center' },
  facts: { ...type.hint, textAlign: 'center' },
  match: { ...type.strong, fontSize: 15, color: colors.rim, textAlign: 'center' },
  missing: { ...type.hint, color: colors.tomatoDark, textAlign: 'center' },
})

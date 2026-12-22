import { StyleSheet, Text, View } from 'react-native'
import { needsOf } from '@/shared/fridge'
import { needsLine } from '@/shared/labels'
import type { DishIngredient } from '@/shared/types'
import { colors, type } from '@/theme'
import { Chip } from './Chip'

/** What the dish needs, marked with what is in the fridge. With an empty fridge nothing is marked as missing. */
export function Ingredients({ ingredients, fridge }: { ingredients: DishIngredient[]; fridge: number[] }) {
  const fridgeIsEmpty = fridge.length === 0
  const needs = needsOf(ingredients, fridge)
  return (
    <View style={styles.section}>
      <Text accessibilityRole="header" style={type.h2}>{needs.length > 0 ? needsLine(needs, fridgeIsEmpty) : 'المكونات'}</Text>
      <View>
        {/* By position: the same ingredient may be listed twice. */}
        {ingredients.map((i, index) => {
          const have = fridge.includes(i.mainId) || fridge.includes(i.id)
          const missing = !fridgeIsEmpty && !i.isStaple && !have
          return (
            <View key={index} accessible style={styles.line}>
              <Text style={[styles.name, missing && styles.missing]}>{i.name}</Text>
              <View style={styles.facts}>
                {i.quantity && <Text style={type.hint}>{i.quantity}</Text>}
                {i.isStaple && <Chip kind="plain" label="أساسي" />}
                {have && <Chip kind="have" label="عندي ✓" />}
                {missing && <Chip kind="missing" label="ناقصك" />}
              </View>
            </View>
          )
        })}
      </View>
    </View>
  )
}

const styles = StyleSheet.create({
  section: { gap: 10 },
  line: {
    minHeight: 48, flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', gap: 12, paddingVertical: 4,
    borderBottomWidth: 2, borderColor: '#dbe3ee',
  },
  name: { ...type.strong, flexShrink: 1 },
  missing: { color: colors.tomatoDark },
  facts: { flexShrink: 1, flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', justifyContent: 'flex-end', gap: 8 },
})

import { Pressable, ScrollView, StyleSheet, Text, View } from 'react-native'
import { useApi } from '@/api/useApi'
import type { DishSummary, PagedResult } from '@/shared/types'
import { type } from '@/theme'
import { Plate } from './Plate'

/** The top of the user's list, without the dish that is already open. Says nothing when there is nothing else. */
export function MoreDishes({ exceptId, onOpen }: { exceptId: string; onOpen: (dishId: string) => void }) {
  const dishes = useApi<PagedResult<DishSummary>>('/api/dishes?pageSize=6')
  const others = dishes.data?.items.filter((d) => d.id !== exceptId).slice(0, 5) ?? []
  if (others.length === 0) return null
  return (
    <View style={styles.section}>
      <Text accessibilityRole="header" style={type.h2}>ولا نفسك في حاجة تانية؟</Text>
      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={styles.bleed} contentContainerStyle={styles.row}>
        {others.map((dish) => (
          <Pressable key={dish.id} accessibilityRole="button" onPress={() => onOpen(dish.id)} style={styles.dish}>
            <Plate url={dish.imageUrl} name={dish.nameAr} size="card" />
            <Text style={styles.name}>{dish.nameAr}</Text>
          </Pressable>
        ))}
      </ScrollView>
    </View>
  )
}

const styles = StyleSheet.create({
  section: { gap: 10 },
  bleed: { marginHorizontal: -20 },
  row: { gap: 18, paddingHorizontal: 20, paddingVertical: 10 },
  dish: { width: 152, gap: 8 },
  name: { ...type.h3, textAlign: 'center' },
})

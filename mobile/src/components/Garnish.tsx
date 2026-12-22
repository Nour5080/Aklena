import { Image } from 'expo-image'
import { StyleSheet, View } from 'react-native'
import type { DishIngredient } from '@/shared/types'

// Copied from client/src/components/Garnish.tsx: change both.
// Arabic ingredient name → its picture on TheMealDB. Only ingredients that look good lying next to a plate.
const pictures: Record<string, string> = {
  'بصل': 'Onion',
  'ثوم': 'Garlic',
  'توم': 'Garlic',
  'فص ثوم': 'Garlic',
  'طماطم': 'Tomatoes',
  'ليمون': 'Lemon',
  'بقدونس': 'Parsley',
  'كزبرة': 'Coriander',
  'كزبرة خضرا': 'Coriander',
  'خيار': 'Cucumber',
  'فلفل حار': 'Chilli',
  'باذنجان': 'Aubergine',
  'جزر': 'Carrots',
  'بطاطس': 'Potatoes',
  'فلفل أحمر': 'Red%20Pepper',
}

/** From the middle of the plate, as shares of its size. */
const places = [
  { x: -0.48, y: -0.35, size: 0.3, turn: '-12deg' },
  { x: 0.49, y: -0.31, size: 0.3, turn: '12deg' },
  { x: -0.5, y: 0.27, size: 0.27, turn: '14deg' },
  { x: 0.51, y: 0.22, size: 0.26, turn: '-10deg' },
]

/** Up to four of the dish's own ingredients around a plate of this size. Decoration: the dish page lists them in text. */
export function Garnish({ ingredients, plate }: { ingredients: DishIngredient[]; plate: number }) {
  const files = [...new Set(ingredients.map((i) => pictures[i.name]).filter(Boolean))].slice(0, places.length)
  return (
    <View pointerEvents="none" accessible={false} importantForAccessibility="no-hide-descendants" style={styles.around}>
      {files.map((file, index) => {
        const { x, y, size, turn } = places[index]!
        return (
          <Image
            key={file} source={`https://www.themealdb.com/images/ingredients/${file}-medium.png`} contentFit="contain" transition={250}
            style={{
              position: 'absolute', width: plate * size, height: plate * size,
              transform: [{ translateX: plate * x }, { translateY: plate * y }, { rotate: turn }],
            }}
          />
        )
      })}
    </View>
  )
}

const styles = StyleSheet.create({
  around: { position: 'absolute', top: 0, bottom: 0, left: 0, right: 0, alignItems: 'center', justifyContent: 'center' },
})

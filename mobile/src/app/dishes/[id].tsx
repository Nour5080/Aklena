import { useLocalSearchParams } from 'expo-router'
import { Text } from 'react-native'
import { useApi } from '@/api/useApi'
import { ErrorMessage, Loading } from '@/components/Message'
import { Plate } from '@/components/Plate'
import { Screen } from '@/components/Screen'
import { errorMessage } from '@/shared/errors'
import type { DishDetails } from '@/shared/types'
import { type } from '@/theme'

/** Only the photo and the name: the rest comes with Task 6.6. */
export default function Dish() {
  const { id } = useLocalSearchParams<{ id: string }>()
  const dish = useApi<DishDetails>(`/api/dishes/${encodeURIComponent(id)}`)
  return (
    <Screen back>
      {dish.loading && <Loading />}
      {dish.error !== undefined && <ErrorMessage onRetry={dish.reload}>{errorMessage(dish.error)}</ErrorMessage>}
      {dish.data && (
        <>
          <Plate url={dish.data.imageUrl} name={dish.data.nameAr} size="full" />
          <Text accessibilityRole="header" style={type.h1}>{dish.data.nameAr}</Text>
        </>
      )}
    </Screen>
  )
}

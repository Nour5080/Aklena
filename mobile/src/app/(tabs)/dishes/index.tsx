import { useLocalSearchParams, useRouter } from 'expo-router'
import { DishList } from '@/components/DishList'

export default function Dishes() {
  const router = useRouter()
  // Other screens open the list with a filter on; `at` makes each time a new list (see listLink).
  const { cuisineId, fridge, at } = useLocalSearchParams<{ cuisineId?: string; fridge?: string; at?: string }>()
  return (
    <DishList
      key={at} start={{ cuisineId: cuisineId ?? '', fridge: fridge === '1' }}
      onOpen={(id) => router.push({ pathname: '/dishes/[id]', params: { id } })}
      onFridge={() => router.push('/dishes/fridge')}
    />
  )
}

import { useLocalSearchParams, useRouter } from 'expo-router'
import { DishList } from '@/components/DishList'

export default function Dishes() {
  const router = useRouter()
  // A dish page opens the list of its cuisine; `at` makes each time a new list.
  const { cuisineId, at } = useLocalSearchParams<{ cuisineId?: string; at?: string }>()
  return (
    <DishList
      key={at} start={{ cuisineId: cuisineId ?? '' }}
      onOpen={(id) => router.push({ pathname: '/dishes/[id]', params: { id } })}
    />
  )
}
